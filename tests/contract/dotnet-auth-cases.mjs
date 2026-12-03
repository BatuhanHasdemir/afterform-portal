import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { randomUUID } from 'node:crypto';
import { test } from 'node:test';
import { request } from '@playwright/test';

const origin = new URL(process.env.AFTERFORM_DOTNET_URL ?? 'http://127.0.0.1:5206');
assert.equal(origin.hostname, '127.0.0.1');
assert.equal(origin.protocol, 'http:');

const fixtures = JSON.parse(readFileSync(new URL('./phase-01-cases.json', import.meta.url), 'utf8'));
const authRoutes = new Set(['/csrf', '/me', '/auth/register', '/auth/login', '/auth/logout',
  '/auth/forgot-password', '/auth/reset-password']);
const cases = Object.values(fixtures).flat().filter(({ path }) => authRoutes.has(path));
const identity = randomUUID().slice(0, 8);

test('portable Phase 1 auth subset on the real .NET host (20 of 44 requests)', async (suite) => {
  assert.equal(cases.length, 20);
  const client = await request.newContext({ baseURL: origin.origin });
  const artistEmail = identity + '@example.invalid';
  try {
    const csrf = async () => {
      const response = await client.get('/api/csrf');
      assert.equal(response.status(), 200);
      return (await response.json()).token;
    };
    const seeded = await client.post('/api/auth/register', {
      headers: { 'X-CSRF-TOKEN': await csrf() },
      data: { displayName: 'Portable contract artist', email: artistEmail, password: randomUUID() },
    });
    assert.equal(seeded.status(), 201);
    for (const [i, entry] of cases.entries()) {
      await suite.test((i + 1) + ' ' + entry.method + ' ' + entry.path, async () => {
        const headers = { ...entry.headersIn };
        if (entry.csrf !== false && entry.method === 'POST') headers['X-CSRF-TOKEN'] = await csrf();
        if (entry.rawJson !== undefined) headers['Content-Type'] = 'application/json';
        let body = entry.json;
        if (body?.email === '{artistEmail}') body = { ...body, email: artistEmail };
        else if (entry.path === '/auth/register' && body?.email)
          body = { ...body, email: body.email.replace('@', '-' + identity + '@') };
        const res = await client.fetch('/api' + entry.path, { method: entry.method, headers, data: entry.rawJson ?? body });
        assert.equal(res.status(), entry.status);
        assert.equal(res.headers()['cache-control'], 'no-store');
        if (entry.body !== undefined) assert.deepEqual(await res.json(), entry.body);
        if (entry.bodyContains !== undefined) {
          const actual = await res.json();
          for (const [key, value] of Object.entries(entry.bodyContains)) assert.deepEqual(actual[key], value);
          if (actual.retryAfterSeconds !== undefined) assert.equal(String(actual.retryAfterSeconds), res.headers()['retry-after']);
        }
        if (entry.bodyBytes !== undefined) assert.equal((await res.body()).byteLength, entry.bodyBytes);
        for (const [name, value] of Object.entries(entry.headers ?? {})) {
          if (value === '{positiveSeconds}') assert.match(res.headers()[name] ?? '', /^[1-9][0-9]*$/);
          else assert.equal(res.headers()[name], value);
        }
        for (const name of entry.absentHeaders ?? []) assert.equal(res.headers()[name], undefined);
      });
    }
  } finally {
    await client.dispose();
  }
});
