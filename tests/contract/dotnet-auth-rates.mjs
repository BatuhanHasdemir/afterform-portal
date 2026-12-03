import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { test } from 'node:test';
import { request } from '@playwright/test';

const url = new URL(process.env.AFTERFORM_DOTNET_URL ?? 'http://127.0.0.1:5206');
assert.equal(url.hostname, '127.0.0.1');
assert.equal(url.protocol, 'http:');

test('login applies matching known and unknown locks and the socket IP budget', async () => {
  const client = await request.newContext({ baseURL: url.origin });
  try {
    const csrf = await (await client.get('/api/csrf')).json();
    const headers = { 'X-CSRF-TOKEN': csrf.token };
    const known = randomUUID() + '@example.invalid';
    const unknown = randomUUID() + '@example.invalid';
    const fixture = await client.post('/api/auth/register', {
      headers, data: { email: known, password: randomUUID(), displayName: 'Rate fixture' },
    });
    assert.equal(fixture.status(), 201);
    const samples = [[], []];
    async function tryLogin(email, measurement, forwarded) {
      const start = performance.now();
      const response = await client.post('/api/auth/login', {
        headers: { ...headers, 'X-Forwarded-For': forwarded },
        data: { email, password: 'Synthetic wrong credential' },
      });
      measurement?.push(performance.now() - start);
      return response;
    }
    for (let i = 0; i < 5; i++) {
      const expected = i === 4 ? 429 : 401;
      const left = await tryLogin(known, i < 4 ? samples[0] : null, '192.0.2.3');
      const right = await tryLogin(unknown, i < 4 ? samples[1] : null, '192.0.2.4');
      for (const response of [left, right]) {
        assert.equal(response.status(), expected);
        assert.equal(response.headers()['cache-control'], 'no-store');
        const body = await response.json();
        if (expected === 401) {
          assert.deepEqual(body, { code: 'auth.invalid_credentials' });
          assert.equal(response.headers()['retry-after'], undefined);
        } else {
          assert.equal(body.code, 'auth.too_many_attempts');
          assert.equal(body.retryAfterSeconds, 900);
          assert.equal(response.headers()['retry-after'], '900');
        }
      }
    }
    const outsideIpBudget = await tryLogin(randomUUID() + '@example.invalid', null, '192.0.2.5');
    assert.equal(outsideIpBudget.status(), 429);
    const limited = await outsideIpBudget.json();
    assert.ok(limited.retryAfterSeconds >= 1 && limited.retryAfterSeconds <= 60);
    assert.equal(outsideIpBudget.headers()['retry-after'], String(limited.retryAfterSeconds));
    const summarize = (observations) => {
      const sorted = [...observations].sort((a, b) => a - b);
      return [sorted[0], (sorted[1] + sorted[2]) / 2, sorted.at(-1)].map(Math.round);
    };
    console.log('Local failure latency (min/median/max ms, four each): known=%s unknown=%s',
      summarize(samples[0]).join('/'), summarize(samples[1]).join('/'));
  } finally {
    await client.dispose();
  }
});
