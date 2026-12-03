import { createHash, createHmac, pbkdf2Sync } from 'node:crypto';
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { ApiError } from '../../web/js/core/errors.js';
import { createPlayer, createRecorder, RETENTION_MS } from '../../web/js/inspector/timeline.js';
import { makeExamples, validateEvent } from '../../web/js/inspector/events.js';
import { loadExamples, RECOVERY, RECIPE, RESET_RECIPE, traceExample, validRecipe } from '../../web/js/inspector/examples.js';
import { notify, publicFailure } from '../../web/js/inspector/observe.js';
import { hex32 } from '../../web/js/lab/hex.js';

const id = 'AAAAAAAAAAAAAAAAAAAAAA';
const valid = {
  schemaVersion: 1, operationId: id, sequence: 0, operation: 'login', source: 'browser',
  stage: 'request_end', state: 'rejected', metrics: { outcome: 'rejected', httpStatus: 401 },
};

test('auth events validate the version, source, operation, state and exact HTTP outcome', () => {
  const result = validateEvent(valid);
  assert.equal(result.kind, 'valid');
  assert.notEqual(result.event, valid);
  assert.ok(Object.isFrozen(result.event));
  assert.ok(Object.isFrozen(result.event.metrics));
  assert.deepEqual(validateEvent({ ...valid, schemaVersion: 2 }), { kind: 'unsupported-version' });
  for (const extra of [
    { operationId: id.slice(0, -1) + 'x' }, { sequence: 64 }, { source: 'server' },
    { stage: 'recovery_apply_end' }, { state: 'completed' }, { operation: 'upload' },
    { metrics: { outcome: 'success', httpStatus: 201 } }, { metrics: { outcome: 'rejected', httpStatus: 404 } },
  ]) assert.equal(validateEvent({ ...valid, ...extra }).kind, 'invalid');
  const example = makeExamples('csrf', id)[0];
  assert.equal(validateEvent(example).kind, 'valid');
  assert.equal(validateEvent({ ...example, explanationKey: 'own-code' }).kind, 'invalid');
  assert.equal(validateEvent({ ...example, algorithmProfile: 'unsupported' }).kind, 'invalid');
  assert.equal(validateEvent({ ...example, operation: 'login' }).kind, 'invalid');
});

test('the auth allowlist rejects raw bodies, credentials, timings, internal outcomes and accessors', () => {
  for (const field of [
    'password', 'confirmation', 'email', 'salt', 'passwordHash', 'derivedKey', 'sessionId', 'cookie', 'header',
    'token', 'resetUrl', 'proof', 'hmacKey', 'privateFile', 'exception', 'requestBody', 'responseBody',
    'accountExists', 'lockoutBranch', 'clockScope', 'offsetMs', 'durationMs', 'timestamp',
  ]) {
    assert.equal(validateEvent({ ...valid, [field]: 'fixture' }).kind, 'invalid');
    assert.equal(validateEvent({ ...valid, metrics: { ...valid.metrics, [field]: 'fixture' } }).kind, 'invalid');
  }
  const hostile = { ...valid };
  Object.defineProperty(hostile, 'password', { get() { assert.fail('getter ran'); } });
  assert.equal(validateEvent(hostile).kind, 'invalid');
  assert.equal(validateEvent(new Proxy({}, { getPrototypeOf() { throw new Error('unavailable'); } })).kind, 'invalid');
});

test('replacing an operation discards stale callbacks and retains ordered detached snapshots', () => {
  let now = 0;
  const trace = createRecorder(() => {}, () => now);
  const stale = trace.begin('login');
  stale('request_start');
  const capture = trace.inspect('login');
  const newer = trace.begin('login');
  stale('request_outcome', 'success', 200);
  newer('token_fetch_start');
  newer('token_fetch_end', 'success', 200);
  newer('request_start');
  newer('request_result', 'csrf_rejected', 400);
  newer('refresh_observed');
  newer('request_result', 'success', 200);
  newer('request_outcome', 'success', 200);
  newer('session_observed');
  newer('request_outcome', 'rejected', 401);
  assert.notEqual(trace.inspect('login').id, capture.id);
  assert.equal(capture.browser.length, 1);
  assert.deepEqual(trace.inspect('login').browser.map((event) => event.stage), ['request_start', 'request_end', 'session_observed']);
  assert.deepEqual(trace.inspect('csrf').browser.map((event) => event.sequence), [0, 1, 2, 3, 4]);
  assert.deepEqual(trace.inspect('login', true).browser, []);
  assert.ok(Object.isFrozen(trace.inspect('login').browser));
  now += RETENTION_MS;
  newer('session_observed');
  assert.deepEqual(trace.inspect('login').browser, []);
});

test('unavailable, aborted, and local validation states never fabricate an HTTP event or a session', () => {
  const trace = createRecorder(() => {});
  let record = trace.begin('registration');
  record('request_outcome', 'validation');
  const validation = trace.inspect('registration').browser;
  assert.equal(validation.length, 1);
  assert.deepEqual(validation[0].metrics, { outcome: 'validation' });
  record = trace.begin('login');
  record('token_fetch_start');
  record('token_fetch_end', 'server_error', 500);
  record('request_outcome', 'unavailable');
  record('session_observed');
  assert.deepEqual(trace.inspect('login').browser.map((event) => event.state), ['unavailable']);
  assert.equal(trace.inspect('csrf').browser[1].metrics.httpStatus, 500);
  record = trace.begin('recovery_apply');
  record('request_outcome', 'aborted');
  assert.equal(trace.inspect('recovery_apply').browser[0].state, 'cancelled');
  trace.clear();
  assert.deepEqual(trace.inspect('recovery_apply').browser, []);
});

test('discard and expiry invalidate both request and CSRF observations before notifying the view', () => {
  let now = 0;
  const reasons = [];
  const trace = createRecorder((reason) => {
    reasons.push(reason);
    if (reason !== 'discard') return;
    for (const lesson of ['login', 'csrf']) {
      const discarded = trace.inspect(lesson);
      assert.equal(discarded.id, null);
      assert.deepEqual(discarded.browser, []);
      assert.ok(discarded.examples.every((event) => event.operationId === id));
    }
  }, () => now);

  const closed = trace.begin('login');
  closed('request_start');
  trace.clear();
  const current = trace.begin('login');
  current('token_fetch_start');
  current('request_start');
  const active = trace.inspect('login').id;
  closed('request_outcome', 'success', 200);
  closed('session_observed');
  assert.equal(trace.inspect('login').id, active);
  assert.deepEqual(trace.inspect('login').browser.map(({ stage }) => stage), ['request_start']);
  now = RETENTION_MS;
  current('request_outcome', 'rejected', 401);
  current('request_result', 'rejected', 401);
  assert.deepEqual(reasons, ['replacement', 'observation', 'discard', 'replacement', 'observation', 'observation', 'discard']);
});

test('the playback model supports deterministic pause, steps, restart and replay', () => {
  const player = createPlayer();
  player.load(3);
  player.play();
  assert.deepEqual(player.tick(), { index: 1, playing: true });
  player.pause();
  assert.deepEqual(player.tick(), { index: 1, playing: false });
  assert.deepEqual(player.seek(0), { index: 0, playing: false });
  player.play();
  player.tick();
  assert.deepEqual(player.tick(), { index: 2, playing: false });
  assert.deepEqual(player.play(), { index: 0, playing: true });
  player.load(2, true);
  assert.deepEqual(player.state(), { index: 0, playing: false });
});

test('observer failures remain local and API faults map to fixed, safe outcome types', () => {
  assert.doesNotThrow(() => notify(() => { throw new Error('fixture renderer'); }, 'request_start'));
  assert.deepEqual(publicFailure(new ApiError({ status: 401, code: 'auth.invalid_credentials' }), false), ['rejected', 401]);
  assert.deepEqual(publicFailure(new ApiError({ status: 500, code: 'server.error' }), false), ['server_error', 500]);
  assert.deepEqual(publicFailure(new ApiError({ status: 0, code: 'network.error' }), false), ['network']);
  assert.deepEqual(publicFailure(new DOMException('fixture', 'AbortError'), false), ['aborted']);
  assert.deepEqual(publicFailure(Error('fixture'), false), ['unavailable']);
});

test('PBKDF2 U1, U2, XOR, variants, V3 layout and truncation agree with independent Node crypto', async () => {
  const { primary, alternate, verified, wrong, prf } = await loadExamples();
  const salt = Buffer.from(RECIPE.salt, 'hex');
  const u1 = createHmac('sha512', RECIPE.password).update(salt).update(Buffer.of(0, 0, 0, 1)).digest();
  const u2 = createHmac('sha512', RECIPE.password).update(u1).digest();
  assert.equal(primary.u1, u1.toString('hex'));
  assert.equal(primary.u2, u2.toString('hex'));
  assert.equal(primary.block, Buffer.from(u1.map((byte, i) => byte ^ u2[i])).toString('hex'));
  assert.equal(primary.derived, pbkdf2Sync(RECIPE.password, salt, 2, 32, 'sha512').toString('hex'));
  assert.equal(alternate.derived, pbkdf2Sync(RECIPE.password, Buffer.from(alternate.salt, 'hex'), 2, 32, 'sha512').toString('hex'));
  assert.equal(verified.derived, primary.derived);
  assert.notEqual(wrong.derived, primary.derived);
  assert.equal(prf.inner, createHash('sha512').update(Buffer.from(prf.innerInput, 'hex')).digest('hex'));
  assert.equal(prf.mac, primary.u1);
  const record = Buffer.from(primary.identityRecord, 'hex');
  assert.deepEqual([record[0], record.readUInt32BE(1), record.readUInt32BE(5), record.readUInt32BE(9)], [1, 2, 2, 16]);
  assert.equal(record.length, 61);
});

test('the reset recipe changes the password, salt and key and derives the displayed replacement chain', async () => {
  const { resetOriginal, resetReplacement, resetPrf, primary, alternate } = await loadExamples();
  assert.notEqual(resetOriginal.passwordBytes, resetReplacement.passwordBytes);
  assert.notEqual(resetOriginal.salt, resetReplacement.salt);
  assert.notEqual(resetOriginal.derived, resetReplacement.derived);
  assert.equal(primary.passwordBytes, alternate.passwordBytes);
  for (const [fixture, record] of [[RESET_RECIPE.original, resetOriginal], [RESET_RECIPE.replacement, resetReplacement]]) {
    const salt = Buffer.from(fixture.salt, 'hex');
    const u1 = createHmac('sha512', fixture.password).update(salt).update(Buffer.of(0, 0, 0, 1)).digest();
    const u2 = createHmac('sha512', fixture.password).update(u1).digest();
    assert.equal(record.passwordBytes, Buffer.from(fixture.password, 'utf8').toString('hex'));
    assert.equal(record.salt, fixture.salt);
    assert.equal(record.u1, u1.toString('hex'));
    assert.equal(record.u2, u2.toString('hex'));
    assert.equal(record.derived, pbkdf2Sync(fixture.password, salt, 2, 32, 'sha512').toString('hex'));
    assert.equal(record.derived, fixture.expected);
  }
  assert.equal(resetPrf.mac, resetReplacement.u1);
});

test('the RFC 4231 inner/outer construction and recovery digest match independent Node crypto', async () => {
  const { rfc, bindings, recoveryDigest } = await loadExamples();
  const key = Buffer.alloc(20, 0x0b);
  const innerBlock = Buffer.alloc(64, 0x36);
  const outerBlock = Buffer.alloc(64, 0x5c);
  for (let i = 0; i < key.length; i++) {
    innerBlock[i] ^= key[i];
    outerBlock[i] ^= key[i];
  }
  const inner = createHash('sha256').update(innerBlock).update('Hi There').digest();
  assert.equal(rfc.inner, inner.toString('hex'));
  assert.equal(rfc.mac, createHash('sha256').update(outerBlock).update(inner).digest('hex'));
  assert.equal(rfc.mac, createHmac('sha256', key).update('Hi There').digest('hex'));
  assert.equal(rfc.mac, RECIPE.hmacExpected);
  assert.notEqual(bindings[0], bindings[1]);
  assert.equal(recoveryDigest, createHash('sha256').update(Buffer.from(RECOVERY.exampleBytes, 'hex')).digest('hex'));
});

test('the reused SHA-256 trace matches SHA-256 of abc and the first compression round', () => {
  const trace = traceExample();
  const block = trace.blocks[0];
  assert.equal(trace.padded.length, 64);
  assert.deepEqual([...trace.padded.slice(0, 4)], [0x61, 0x62, 0x63, 0x80]);
  assert.equal(trace.padded[63], 24);
  assert.equal(hex32(block.schedule[0]), '61626380');
  assert.equal(hex32(block.schedule[15]), '00000018');
  assert.equal(hex32(block.rounds[0].T1), '54da50e8');
  assert.equal(hex32(block.rounds[0].T2), '08909ae5');
  assert.equal(block.rounds.length, 64);
  assert.equal(Buffer.from(trace.digest).toString('hex'), createHash('sha256').update('abc').digest('hex'));
});

test('synthetic recipes reject modified references and unknown metadata', async () => {
  assert.ok(validRecipe(RECIPE));
  for (const input of [
    { ...RECIPE, version: 2 }, { ...RECIPE, iterations: 220_000 }, { ...RECIPE, rawBody: {} },
    { ...RECIPE, hmacExpected: 'f'.repeat(64) }, { ...RECIPE, pbkdf2Expected: '0'.repeat(64) },
  ]) {
    assert.equal(validRecipe(input), false);
    await assert.rejects(loadExamples(input), /Unsupported educational recipe/);
  }
});
