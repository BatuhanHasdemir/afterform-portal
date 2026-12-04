import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { request as sendHttp } from 'node:http';
import { setTimeout as sleep } from 'node:timers/promises';
import test from 'node:test';
import { request } from '@playwright/test';

const project = process.env.AFTERFORM_DOTNET_PROJECT ?? '';
const origin = new URL(process.env.AFTERFORM_DOTNET_URL ?? 'http://127.0.0.1');
assert.match(project, /^afterform-p3-remp4[0-9a-f]{8}$/);
assert.equal(origin.hostname, '127.0.0.1');
assert.ok(origin.port);
const app = project + '-app-1';
const db = project + '-db-1';
function docker(...args) {
  return execFileSync('docker', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], timeout: 30000 }).trim();
}
assert.equal(docker('port', app, '8080/tcp'), origin.host);
for (const [container, service] of [[app, 'app'], [db, 'db']]) {
  assert.equal(docker('inspect', '--format',
    '{{index .Config.Labels "com.docker.compose.project"}}/{{index .Config.Labels "com.docker.compose.service"}}', container),
  project + '/' + service);
}

test('media persists across a database and app restart while orphan files and traces are discarded', async () => {
  const client = await request.newContext({ baseURL: origin.origin });
  const register = { email: randomUUID() + '@example.invalid', password: randomUUID(), displayName: 'Durability fixture' };
  const publicBytes = Buffer.from('ID3\0disposable audio fixture 0123456789');
  const stagingDir = '/var/afterform/media/staging';
  const leftover = stagingDir + '/' + randomUUID() + '.part';
  const orphan = '/var/afterform/media/files/' + randomUUID();
  const csrf = async () => ({ 'X-CSRF-TOKEN': (await (await client.get('/api/csrf')).json()).token });
  const upload = async title => client.post('/api/demos', {
    headers: await csrf(), multipart: { title, genre: 'rock',
      file: { name: 'Durability.mp3', mimeType: 'audio/mpeg', buffer: publicBytes } },
  });
  try {
    assert.equal((await client.post('/api/auth/register', { headers: await csrf(), data: register })).status(), 201);
    assert.equal((await client.post('/api/auth/login', { headers: await csrf(),
      data: { email: register.email, password: register.password } })).status(), 200);

    docker('exec', app, 'chmod', '500', stagingDir);
    try {
      const failed = await upload('Unavailable staging');
      assert.equal(failed.status(), 500);
      assert.deepEqual(await failed.json(), { code: 'server.error' });
    } finally { docker('exec', app, 'chmod', '755', stagingDir); }
    assert.equal((await (await client.get('/api/demos')).json()).total, 0);

    const broken = await client.post('/api/demos', {
      headers: { ...await csrf(), 'Content-Type': 'multipart/form-data; boundary=fixture' },
      data: '--fixture\r\nContent-Disposition: form-data; name="file"; filename="partial.mp3"\r\n\r\nID3partial',
    });
    assert.equal(broken.status(), 400);
    assert.equal((await (await client.get('/api/demos')).json()).total, 0);
    const stagedCount = () => Number(docker('exec', app, 'sh', '-c', 'find /var/afterform/media/staging -type f | wc -l'));
    assert.equal(stagedCount(), 0);

    const authHeader = await csrf();
    const cookies = (await client.storageState()).cookies.map(cookie => cookie.name + '=' + cookie.value).join('; ');
    const inFlight = sendHttp(new URL('/api/demos', origin), {
      method: 'POST',
      headers: { ...authHeader, Cookie: cookies, 'Content-Type': 'multipart/form-data; boundary=cancel-fixture',
        'Content-Length': '5000000' },
    });
    inFlight.on('error', () => { /* This fixture closes its own connection. */ });
    try {
      inFlight.write('--cancel-fixture\r\nContent-Disposition: form-data; name="file"; filename="cancel.mp3"\r\n\r\nID3');
      inFlight.write(Buffer.alloc(96 * 1024));
      for (let poll = 0; poll < 20 && stagedCount() === 0; poll++) await sleep(100);
      assert.equal(stagedCount(), 1, 'a real upload reached staging before cancellation');
    } finally {
      inFlight.destroy();
    }
    for (let poll = 0; poll < 20 && stagedCount() !== 0; poll++) await sleep(100);
    assert.equal(stagedCount(), 0, 'the disconnected upload was removed');
    assert.equal((await (await client.get('/api/demos')).json()).total, 0);

    const created = await upload('Restart fixture');
    assert.equal(created.status(), 201);
    const location = created.headers().location;
    const trace = '/api/inspector/traces/' + created.headers()['x-af-operation-id'];
    assert.equal((await client.get(trace)).status(), 200);
    docker('exec', app, 'touch', '-d', '3 hours ago', leftover, orphan);
    docker('restart', db);
    docker('restart', app);
    for (let attempt = 0; attempt < 60; attempt++) {
      const ready = await client.get('/health/ready', { timeout: 2000 }).catch(() => null);
      if (ready?.status() === 200) break;
      await sleep(500);
    }
    const detail = await client.get(location);
    assert.equal(detail.status(), 200);
    assert.equal((await detail.json()).file.sha256, createHash('sha256').update(publicBytes).digest('hex'));
    const audio = await client.get(location + '/audio');
    assert.equal(audio.status(), 200);
    assert.deepEqual(await audio.body(), publicBytes);
    assert.equal((await client.get(trace)).status(), 404);
    for (let attempt = 0; attempt < 10; attempt++) {
      if (docker('exec', app, 'sh', '-c', 'if test -e "$1" || test -e "$2"; then echo present; else echo cleared; fi',
        'test', leftover, orphan) === 'cleared') return;
      await sleep(200);
    }
    assert.fail('Startup reconciliation left old orphan fixtures in storage');
  } finally { await client.dispose(); }
});
