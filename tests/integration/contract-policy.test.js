import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { after, before, beforeEach, test } from 'node:test';
import { ADMIN, ARTIST, ARTIST2, startMock } from './helpers.js';

const cases = JSON.parse(readFileSync(new URL('../contract/phase-01-cases.json', import.meta.url), 'utf8'));
const users = { artist: ARTIST, artist2: ARTIST2, admin: ADMIN };
let mock;

before(async () => {
  mock = await startMock();
});
beforeEach(async () => {
  await mock.reset();
});
after(async () => {
  await mock?.stop();
});

for (const [name, requests] of Object.entries(cases)) {
  test(name, async () => {
    const clients = new Map();
    async function clientFor(actor) {
      if (!clients.has(actor)) {
        const client = mock.client();
        if (actor) await client.loginAs(users[actor]);
        clients.set(actor, client);
      }
      return clients.get(actor);
    }

    const values = { artistEmail: ARTIST.email };
    if (requests.some(({ path }) => path.includes('{ownedDemo}'))) {
      const artist = await clientFor('artist');
      const { items: [demo] } = await (await artist.fetch('/api/demos')).json();
      values.ownedDemo = demo.id;
      values.mediaSize = demo.file.sizeBytes;
    }
    const substitute = (value) => value.replace(/\{(\w+)\}/g, (_, variable) => {
      assert.ok(variable in values, 'known fixture variable: ' + variable);
      return values[variable];
    });

    for (const request of requests) {
      const {
        actor, method = 'GET', path, csrf, json, rawJson, status, body, bodyContains,
        bodyBytes, headers, headersIn, absentHeaders,
      } = request;
      const client = await clientFor(actor);
      const requestJson = json?.email === '{artistEmail}' ? { ...json, email: values.artistEmail } : json;
      const res = await client.fetch('/api' + substitute(path), {
        method,
        csrf: csrf ?? method !== 'OPTIONS',
        json: requestJson,
        body: rawJson,
        headers: rawJson === undefined ? headersIn : { ...headersIn, 'Content-Type': 'application/json' },
      });
      const label = method + ' ' + path + ' as ' + (actor ?? 'guest');
      assert.equal(res.status, status, label);
      if (body !== undefined) assert.deepEqual(await res.json(), body, label);
      if (bodyContains) {
        const actual = await res.json();
        for (const [key, value] of Object.entries(bodyContains)) assert.deepEqual(actual[key], value, label);
      }
      if (bodyBytes !== undefined) {
        const expected = typeof bodyBytes === 'number' ? bodyBytes : Number(substitute(bodyBytes));
        assert.equal((await res.arrayBuffer()).byteLength, expected, label);
      }
      for (const [header, value] of Object.entries(headers ?? {})) {
        if (value === '{positiveSeconds}') assert.match(res.headers.get(header) ?? '', /^[1-9][0-9]*$/, label);
        else assert.equal(res.headers.get(header), substitute(value), label);
      }
      for (const header of absentHeaders ?? []) assert.equal(res.headers.get(header), null, label);
    }
  });
}
