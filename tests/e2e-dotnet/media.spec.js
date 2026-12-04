import { expect, test } from '@playwright/test';
import { execFileSync } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { toneMp3 } from '../../dev-mock/make-fixtures.mjs';

test.beforeAll(() => {
  const project = process.env.AFTERFORM_DOTNET_PROJECT ?? '';
  const url = new URL(process.env.AFTERFORM_DOTNET_URL ?? 'http://127.0.0.1');
  if (!/^afterform-p3-remp4[0-9a-f]{8}$/.test(project) || url.hostname !== '127.0.0.1' || !url.port)
    throw new Error('Select a dedicated AFTER/FORM verification Compose project.');
  const app = project + '-app-1';
  const docker = (...args) => execFileSync('docker', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
  const labels = docker('inspect', '--format',
    '{{index .Config.Labels "com.docker.compose.project"}}/{{index .Config.Labels "com.docker.compose.service"}}', app);
  if (labels !== project + '/app' || docker('port', app, '8080/tcp') !== url.host)
    throw new Error('The Chrome fixture does not own the selected port.');
});

const password = 'synthetic media contract credential';
const fixture = toneMp3({ frequency: 440, seconds: 1 });
const changed = Buffer.from(fixture);
changed[500] ^= 1;

async function register(request, email) {
  const pair = await request.get('/api/csrf');
  const response = await request.post('/api/auth/register', {
    headers: { 'X-CSRF-TOKEN': (await pair.json()).token },
    data: { email, password, displayName: 'Fixture artist' },
  });
  expect(response.status()).toBe(201);
}

async function signIn(page, email, next) {
  await page.goto('/login.html?next=' + encodeURIComponent(next));
  await page.locator('#login-email').fill(email);
  await page.locator('#login-password').fill(password);
  const login = page.waitForResponse(response =>
    response.url().endsWith('/api/auth/login') && response.request().method() === 'POST');
  await page.locator('#login-form button[type=submit]').click();
  expect((await login).status()).toBe(200);
  await expect(page).toHaveURL(new RegExp(next.replaceAll('.', '\\.').replaceAll('/', '\\/') + '$'));
}

test('artist upload, private playback, local integrity and administrator review on real MySQL', async ({ page, browser }) => {
  const title = 'Browser media ' + randomUUID();
  const email = randomUUID() + '@example.invalid';
  await register(page.request, email);
  // Simulate the reported optional resource failure in an otherwise clean Chrome profile.
  await page.route('**/js/components/fingerprint.js', route => route.abort('blockedbyclient'));
  await signIn(page, email, '/portal/upload.html');
  const upload = page.locator('[data-upload-inspector] details.inspector');
  await upload.locator('summary').first().click();
  await page.locator('#upload-title-input').fill(title);
  await page.locator('#upload-genre').selectOption('rock');
  await page.locator('#upload-file').setInputFiles({ name: 'Public fixture.mp3', mimeType: 'audio/mpeg', buffer: fixture });
  const mutations = [];
  page.on('request', request => {
    const path = new URL(request.url()).pathname;
    if (path.startsWith('/api/')) mutations.push(request.method() + ' ' + path);
  });
  const response = page.waitForResponse(reply => reply.request().method() === 'POST' && reply.url().endsWith('/api/demos'));
  await page.locator('#upload-form button[type=submit]').click();
  const created = await response;
  expect(created.status()).toBe(201);
  const demo = await created.json();
  expect(demo.file.sha256).toBe(createHash('sha256').update(fixture).digest('hex'));
  await expect(upload.locator('.inspector__timeline .inspector__origin--browser').first()).toBeVisible();
  await expect(upload.locator('.inspector__timeline .inspector__origin--server')).toHaveCount(4);
  await expect(upload.locator('.inspector__timeline .inspector__origin--example')).toHaveCount(2);
  expect(mutations.filter(line => line === 'POST /api/demos')).toHaveLength(1);
  expect(mutations.filter(line => line.startsWith('GET /api/inspector/traces/'))).toHaveLength(1);
  const beforeReplay = mutations.length;
  await upload.locator('.inspector__timeline button').first().focus();
  await page.keyboard.press('End');
  await page.keyboard.press('ArrowLeft');
  expect(mutations).toHaveLength(beforeReplay);
  await upload.locator('summary').first().click();
  expect(await upload.evaluate(node => /HTTP 201|metadata_committed/.test(node.textContent))).toBe(false);

  await page.getByRole('link', { name: 'Devam et', exact: true }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(title);
  const detailUrl = page.url();
  const audio = page.locator('audio');
  const audioPath = await audio.getAttribute('src');
  const ranged = await page.request.get(audioPath, { headers: { Range: 'bytes=5-31' } });
  expect(ranged.status()).toBe(206);
  expect(await ranged.body()).toEqual(fixture.subarray(5, 32));

  await page.setViewportSize({ width: 390, height: 844 });
  const verify = page.locator('.verify details.inspector');
  await verify.locator('summary').first().click();
  const input = page.locator('.verify input[type=file]');
  const previousRequests = mutations.length;
  await input.setInputFiles({ name: 'Public fixture.mp3', mimeType: 'audio/mpeg', buffer: fixture });
  await expect(page.locator('.verify-result__message')).toContainText('Eşleşiyor');
  // Hold the old native hash while a second file completes. Its eventual answer must stay stale.
  await page.evaluate(() => {
    const native = crypto.subtle.digest.bind(crypto.subtle);
    crypto.subtle.digest = (algorithm, data) => {
      crypto.subtle.digest = native;
      return new Promise(resolve => {
        window.releaseMediaDigest = () => native(algorithm, data).then(resolve);
      });
    };
  });
  await input.setInputFiles({ name: 'Held fixture.mp3', mimeType: 'audio/mpeg', buffer: fixture });
  await expect.poll(() => page.evaluate(() => typeof window.releaseMediaDigest)).toBe('function');
  await input.setInputFiles({ name: 'Changed fixture.mp3', mimeType: 'audio/mpeg', buffer: changed });
  await expect(page.locator('.verify-result__message')).toContainText('Eşleşmiyor');
  await expect(verify.locator('.inspector__lifecycle')).toContainText('Eşleşmiyor');
  await page.evaluate(() => window.releaseMediaDigest());
  await expect(page.locator('.verify-result__message')).toContainText('Eşleşmiyor');
  expect(mutations).toHaveLength(previousRequests);
  await verify.locator('.inspector__timeline button').filter({ hasText: 'Değişen tek girdi biti' }).click();
  await verify.getByText('Teknik ayrıntılar', { exact: true }).click();
  await expect(verify.getByText('124 / 256', { exact: true })).toBeVisible();

  await page.goto('/portal/demos.html');
  await expect(page.getByRole('link').filter({ hasText: title })).toBeVisible();
  await page.locator('.menu-toggle').click();
  await page.getByRole('button', { name: 'Çıkış yap' }).click();
  await expect(page).toHaveURL(/\/login\.html$/);

  const adminContext = await browser.newContext({ baseURL: new URL(detailUrl).origin, locale: 'tr-TR' });
  try {
    const admin = await adminContext.newPage();
    await signIn(admin, 'phase5-browser-admin@example.invalid', '/admin/');
    await admin.locator('#filter-q').fill(title);
    await admin.getByRole('button', { name: new RegExp(title) }).click();
    const review = admin.locator('#review-panel');
    await expect(review.getByRole('heading', { name: title })).toBeFocused();
    await review.getByRole('radio', { name: 'Kabul edildi' }).check();
    await review.getByLabel('Sanatçıya not').fill('Tarayıcı doğrulama notu');
    const saved = admin.waitForResponse(reply => reply.request().method() === 'PATCH' && reply.url().endsWith('/status'));
    await review.getByRole('button', { name: 'Kararı kaydet' }).click();
    expect((await saved).status()).toBe(200);
    await expect(review.getByText('Tarayıcı doğrulama notu')).toBeVisible();
    await admin.getByRole('button', { name: 'Çıkış yap' }).click();
    await expect(admin).toHaveURL(/\/login\.html$/);
  } finally {
    await adminContext.close();
  }
});

test('clean Chrome loads navigation and English synthetic teaching controls', async ({ page }) => {
  await page.goto('/security.html#inspector');
  await page.evaluate(() => localStorage.setItem('lang', 'en'));
  await page.reload();
  await expect(page.locator('details.inspector')).toBeVisible();
  const panel = page.locator('details.inspector');
  await expect(panel.getByRole('option', { name: 'MP3 upload' })).toBeAttached();
  await expect(panel.getByRole('option', { name: 'Local file integrity' })).toBeAttached();
  await panel.getByRole('button', { name: 'Instructor view' }).click();
  await expect(page.getByRole('dialog').locator('svg').first()).toBeAttached();
  await page.keyboard.press('Escape');
  await expect(panel.getByRole('button', { name: 'Instructor view' })).toBeFocused();
});
