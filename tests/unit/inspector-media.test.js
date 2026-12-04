import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import test from 'node:test';
import { newOperationId, validateEvent } from '../../web/js/inspector/events.js';
import { createRecorder, RETENTION_MS } from '../../web/js/inspector/timeline.js';
import { sha256 } from '../../web/js/lab/sha256.js';

test('upload observations distinguish transport from file bytes and reject private fields', () => {
  const common = { schemaVersion: 1, operationId: newOperationId(), operation: 'upload', sequence: 0 };
  const progress = { ...common, source: 'browser', stage: 'transfer_progress', state: 'observed',
    metrics: { sentBytes: 100000120, totalBytes: 100000200 } };
  assert.equal(validateEvent(progress).kind, 'valid');
  assert.equal(validateEvent({ ...progress, metrics: { ...progress.metrics, filename: 'private' } }).kind, 'invalid');
  assert.equal(validateEvent({ ...progress, metrics: { ...progress.metrics, totalBytes: 101000001 } }).kind, 'invalid');
  const server = { ...common, source: 'server', stage: 'stream_completed', state: 'completed', metrics: { fileBytes: 100000000 } };
  assert.equal(validateEvent(server).kind, 'valid');
  assert.equal(validateEvent({ ...server, metrics: { fileBytes: 100000001 } }).kind, 'invalid');
  assert.equal(validateEvent({ ...server, operation: 'login' }).kind, 'invalid');
  assert.equal(validateEvent({ ...server, operation: 'file_verification' }).kind, 'invalid');
});

test('sampling is bounded and closed or superseded media writers cannot publish', () => {
  let now = 0;
  const recorder = createRecorder(() => {}, () => now);
  recorder.begin('upload');
  const first = recorder.mediaWriter('upload');
  for (let bytes = 1; bytes <= 100; bytes++) first.emit('transfer_progress', 'observed', { sentBytes: bytes, totalBytes: 100 });
  assert.equal(recorder.inspect('upload').media.length, 16);
  assert.deepEqual(recorder.inspect('upload', true).media, []);
  recorder.begin('file_verification');
  const second = recorder.mediaWriter('file_verification');
  first.emit('digest_compared', 'observed', { outcome: 'mismatch' });
  second.emit('digest_compared', 'observed', { outcome: 'match' });
  assert.deepEqual(recorder.inspect('file_verification').media.map(event => event.metrics.outcome), ['match']);
  now = RETENTION_MS;
  assert.deepEqual(recorder.inspect('file_verification').media, []);
  recorder.clear();
  second.emit('digest_compared', 'observed', { outcome: 'mismatch' });
  assert.deepEqual(recorder.inspect('file_verification').media, []);
});

test('abc and abb differ by one input bit and 124 output bits', () => {
  const original = Buffer.from('abc');
  const changed = Buffer.from('abb');
  assert.equal(original[2] ^ changed[2], 1);
  const digests = [original, changed].map(bytes => Buffer.from(sha256(bytes)));
  for (const [index, bytes] of [original, changed].entries())
    assert.deepEqual(digests[index], createHash('sha256').update(bytes).digest());
  const bits = digests[0].reduce((sum, byte, i) => sum + (byte ^ digests[1][i]).toString(2).replaceAll('0', '').length, 0);
  assert.equal(bits, 124);
});
