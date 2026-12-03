import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { setTimeout as sleep } from 'node:timers/promises';
import { test } from 'node:test';
import { request } from '@playwright/test';

const project = process.env.AFTERFORM_DOTNET_PROJECT ?? '';
const origin = new URL(process.env.AFTERFORM_DOTNET_URL ?? 'http://127.0.0.1:5234');
assert.match(project, /^afterform-p3-rem[a-z0-9]{8,12}$/);
assert.equal(origin.hostname, '127.0.0.1');
assert.equal(origin.protocol, 'http:');
assert.ok(origin.port, 'use an explicit isolated host port');

const app = project + '-app-1';
const db = project + '-db-1';

function docker(...args) {
  const result = spawnSync('docker', args, { encoding: 'utf8', timeout: 30_000 });
  assert.equal(result.status, 0, 'scoped Docker ' + args[0] + ' failed');
  return { stdout: result.stdout.trimEnd(), stderr: result.stderr.trimEnd() };
}

async function waitForReadiness(client) {
  for (let n = 0; n < 35; n++) {
    const result = await client.get('/health/ready', { timeout: 3000 }).catch(() => null);
    if (result?.status() === 200) return;
    await sleep(500);
  }
  assert.fail('the disposable database did not recover readiness');
}

test('signed-in and guest HTTP routes retain their boundaries while real MySQL is stopped', { timeout: 150_000 }, async () => {
  for (const [container, service] of [[app, 'app'], [db, 'db']]) {
    assert.equal(docker('inspect', '--format',
      '{{index .Config.Labels "com.docker.compose.project"}}/{{index .Config.Labels "com.docker.compose.service"}}',
      container).stdout, project + '/' + service);
  }
  assert.equal(docker('port', app, '8080/tcp').stdout, '127.0.0.1:' + origin.port);
  assert.equal(docker('inspect', '--format', '{{.State.Running}}', db).stdout, 'true');

  const [member, guest] = await Promise.all([
    request.newContext({ baseURL: origin.origin, timeout: 50_000 }),
    request.newContext({ baseURL: origin.origin, timeout: 50_000 }),
  ]);
  try {
    await waitForReadiness(guest);
    const email = randomUUID() + '@example.invalid';
    const password = randomUUID();
    const initialCsrf = (await (await member.get('/api/csrf')).json()).token;
    const registration = await member.post('/api/auth/register', {
      data: { email, displayName: 'Outage fixture artist', password },
      headers: { 'X-CSRF-TOKEN': initialCsrf },
    });
    assert.equal(registration.status(), 201);
    const login = await member.post('/api/auth/login', {
      data: { email, password }, headers: { 'X-CSRF-TOKEN': initialCsrf },
    });
    assert.equal(login.status(), 200);
    assert.equal((await member.get('/api/me')).status(), 200);
    const memberCsrf = (await (await member.get('/api/csrf')).json()).token;
    const guestCsrf = (await (await guest.get('/api/csrf')).json()).token;
    const cookies = (await member.storageState()).cookies.map((entry) => entry.value);
    const sensitive = [email, password, initialCsrf, memberCsrf, guestCsrf, ...cookies];
    const startedAt = new Date().toISOString();
    const failures = [];

    async function observe(client, category, method, path, status, code, options = {}) {
      const response = await client.fetch(path, { method, ...options }).catch(() => null);
      if (!response) {
        failures.push(category + ': no HTTP response');
        return;
      }
      const actual = response.status();
      const headers = response.headers();
      const raw = await response.text();
      const body = headers['content-type']?.startsWith('application/json')
        ? await response.json().catch(() => null) : null;
      const checks = [
        [actual === status, 'HTTP ' + actual + ', expected ' + status],
        [Boolean(headers['content-security-policy']) && headers['x-content-type-options'] === 'nosniff'
          && headers['referrer-policy'] === 'no-referrer', 'missing boundary security headers'],
        [!path.startsWith('/api') && !path.startsWith('/health') || headers['cache-control'] === 'no-store', 'missing no-store'],
        [!sensitive.some((value) => raw.includes(value)), 'response contained a fixture secret'],
      ];
      if (code) checks.push([body?.code === code && Object.keys(body).length === 1, 'incorrect sanitized error envelope']);
      if (method === 'HEAD') checks.push([raw.length === 0, 'HEAD returned a body']);
      if (method === 'OPTIONS') checks.push([!headers.allow && !headers['access-control-allow-origin'], 'method/CORS discovery disclosed']);
      if (path === '/health/ready' && !code) checks.push([body?.status === 'Unhealthy' && Object.keys(body).length === 1, 'incorrect readiness body']);
      if (path === '/health/live') checks.push([body?.status === 'Healthy' && Object.keys(body).length === 1, 'incorrect liveness body']);
      if (path === '/') checks.push([headers['content-type']?.startsWith('text/html') && raw.includes('AFTER/FORM'), 'landing page not served']);
      if (path === '/js/lab/sha256.js') checks.push([headers['content-type']?.startsWith('text/javascript') && raw.length > 0, 'asset not served']);
      for (const [ok, problem] of checks) if (!ok) failures.push(category + ': ' + problem);
      console.log('%s HTTP %d, %s', category, actual,
        checks.every(([ok]) => ok) ? 'expected response' : 'boundary mismatch');
    }

    try {
      docker('stop', '--time', '10', db);
      assert.equal(docker('inspect', '--format', '{{.State.Running}}', db).stdout, 'false');
      await Promise.all([
        observe(member, 'member /me', 'GET', '/api/me', 500, 'server.error'),
        observe(member, 'member HEAD /me', 'HEAD', '/api/me', 500),
        observe(member, 'member CSRF', 'GET', '/api/csrf', 500, 'server.error'),
        observe(member, 'member logout', 'POST', '/api/auth/logout', 500, 'server.error',
          { headers: { 'X-CSRF-TOKEN': memberCsrf } }),
        observe(member, 'member landing', 'GET', '/', 200),
        observe(member, 'member static module', 'GET', '/js/lab/sha256.js', 200),
        observe(member, 'member liveness', 'GET', '/health/live', 200),
        observe(member, 'member readiness', 'GET', '/health/ready', 503),
        observe(member, 'member OPTIONS', 'OPTIONS', '/api/auth/login', 404, 'not_found'),
        observe(guest, 'guest landing', 'GET', '/', 200),
        observe(guest, 'guest static module', 'GET', '/js/lab/sha256.js', 200),
        observe(guest, 'guest liveness', 'GET', '/health/live', 200),
        observe(guest, 'guest readiness', 'GET', '/health/ready', 503),
        observe(guest, 'guest OPTIONS', 'OPTIONS', '/api/auth/login', 404, 'not_found'),
        observe(guest, 'guest /me', 'GET', '/api/me', 401, 'auth.unauthenticated'),
        observe(guest, 'guest API fallback', 'GET', '/api/unknown', 404, 'not_found'),
        observe(guest, 'guest login needing DB', 'POST', '/api/auth/login', 500, 'server.error',
          { headers: { 'X-CSRF-TOKEN': guestCsrf }, data: { email, password } }),
        observe(guest, 'guest forged malformed JSON', 'POST', '/api/auth/login', 400, 'csrf.invalid',
          { headers: { 'Content-Type': 'application/json' }, data: '{' }),
        observe(guest, 'guest valid CSRF malformed JSON', 'POST', '/api/auth/login', 400, 'validation.failed',
          { headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': guestCsrf }, data: '{' }),
      ]);
      const afterLogs = docker('logs', '--since', startedAt, app);
      const log = afterLogs.stdout + '\n' + afterLogs.stderr;
      const unhandled = (log.match(/unhandled exception/gi) ?? []).length;
      const sanitized = (log.match(/Application request failed \(\w+\)\./g) ?? []).length;
      const rawFault = /MySqlException\s*:|while iterating over the results|^\s+at .*Afterform\.|connection string|Password\s*=/im.test(log);
      const secret = sensitive.some((value) => log.includes(value));
      console.log('Fault log audit: %d unhandled, %d sanitized, raw fault=%s, fixture secret=%s',
        unhandled, sanitized, rawFault, secret);
      if (unhandled || rawFault || secret || sanitized !== 5) failures.push('fault log boundary did not match');
    } finally {
      docker('start', db);
      await waitForReadiness(guest);
    }
    assert.equal((await member.get('/api/me')).status(), 200, 'original signed-in session after MySQL restart');
    assert.deepEqual(failures, []);
  } finally {
    await Promise.all([member.dispose(), guest.dispose()]);
  }
});
