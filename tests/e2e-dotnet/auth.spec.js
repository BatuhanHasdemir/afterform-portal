import { execFileSync } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { expect, test } from '@playwright/test';

const project = process.env.AFTERFORM_DOTNET_PROJECT;
if (!/^afterform-p3-[a-z0-9]{8,24}$/.test(project ?? '')) {
  throw new Error('Set AFTERFORM_DOTNET_PROJECT to the disposable Phase 3 Compose project.');
}
const app = project + '-app-1';

function docker(args) {
  return execFileSync('docker', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
}

function checkLabel(container) {
  const owner = docker(['inspect', '--format', '{{index .Config.Labels "com.docker.compose.project"}}', container]);
  if (owner !== project) throw new Error('The browser target container does not belong to the verification project.');
}

async function submit(page, form, route, status) {
  const response = page.waitForResponse((reply) => new URL(reply.url()).pathname === '/api/auth/' + route
    && reply.request().method() === 'POST');
  await page.locator('#' + form + ' [type=submit]').click();
  expect((await response).status()).toBe(status);
}

async function login(page, email, password) {
  await page.goto('/login.html?next=%2F', { waitUntil: 'load' });
  await expect(page.locator('#login-form [type=submit]')).toBeVisible();
  await page.locator('#login-email').fill(email);
  await page.locator('#login-password').fill(password);
  await submit(page, 'login-form', 'login', 200);
  await page.waitForURL((url) => url.pathname === '/');
  await expect(page.locator('[data-i18n="nav.logout"]')).toBeVisible();
}

test('artist registration, login, restart, logout and private recovery work on ASP.NET Core', async ({ page, browser }) => {
  const database = project + '-db-1';
  checkLabel(app);
  checkLabel(database);
  const email = randomUUID() + '@example.invalid';
  const firstPassword = randomUUID();
  const newPassword = randomUUID();
  const secondBrowser = await browser.newContext({ baseURL: process.env.AFTERFORM_DOTNET_URL ?? 'http://127.0.0.1:5206' });
  try {
    await page.goto('/register.html?next=%2F', { waitUntil: 'load' });
    await page.locator('#register-name').fill('Synthetic Artist');
    await page.locator('#register-email').fill(email);
    await page.locator('#register-password').fill(firstPassword);
    await submit(page, 'register-form', 'register', 201);
    await page.waitForURL((url) => url.pathname === '/login.html');
    expect((await page.request.get('/api/me')).status()).toBe(401);

    await login(page, email, firstPassword);
    await expect(page.locator('.account__name')).toHaveText('Synthetic Artist');
    await page.goto('/admin/');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Bu sayfaya erişimin yok');
    await expect(page.locator('#review-panel')).toHaveCount(0);
    await page.goto('/');
    const secondPage = await secondBrowser.newPage();
    await login(secondPage, email, firstPassword);
    const pairBefore = await (await secondPage.request.get('/api/csrf')).json();
    for (const service of [app, database]) {
      docker(['restart', service]);
      await expect.poll(async () => {
        try { return (await secondPage.request.get('/health/ready')).status(); } catch { return 0; }
      }, { timeout: 12_000 }).toBe(200);
      expect((await secondPage.request.get('/api/me')).status()).toBe(200);
      const pairAfter = await (await secondPage.request.get('/api/csrf')).json();
      expect(pairBefore.token === pairAfter.token).toBe(true);
    }

    const logout = page.waitForResponse((reply) => new URL(reply.url()).pathname === '/api/auth/logout');
    await page.locator('[data-i18n="nav.logout"]').click();
    expect((await logout).status()).toBe(204);
    await page.waitForURL((url) => url.pathname === '/login.html');
    expect((await page.request.get('/api/me')).status()).toBe(401);
    expect((await secondPage.request.get('/api/me')).status()).toBe(200);

    await page.goto('/forgot-password.html', { waitUntil: 'load' });
    await page.locator('#forgot-email').fill(email);
    await submit(page, 'forgot-form', 'forgot-password', 202);
    await expect(page.locator('[data-sent]')).toBeVisible();
    let link;
    await expect.poll(() => {
      const records = docker(['exec', app, 'sh', '-c',
        'for message in /var/afterform/recovery/*.mail.json; do if [ -f "$message" ]; then cat "$message"; printf "\\n"; fi; done']);
      link = records.split('\n').filter(Boolean).map((line) => JSON.parse(line)).find((entry) => entry.to === email)?.link;
      return typeof link === 'string';
    }, { timeout: 12_000 }).toBe(true);
    const target = new URL(link);
    if (target.origin !== new URL(page.url()).origin || target.pathname !== '/reset-password.html')
      throw new Error('Private recovery delivery used an unexpected origin or path.');
    await page.goto(link, { waitUntil: 'load' }).catch(() => { throw new Error('Could not open the local recovery page.'); });
    expect(new URL(page.url()).search === '').toBe(true);
    await page.locator('#reset-password').fill(newPassword);
    await submit(page, 'reset-form', 'reset-password', 204);
    await page.waitForURL((url) => url.pathname === '/login.html');
    expect((await secondPage.request.get('/api/me')).status()).toBe(401);
    await login(page, email, newPassword);
    await expect(page.locator('.account__name')).toHaveText('Synthetic Artist');
  } finally {
    await secondBrowser.close();
  }
});

test('the existing Hash Lab keeps all six digest comparisons on the .NET host', async ({ page }) => {
  await page.goto('/lab/compare.html');
  const text = 'AFTER/FORM browser fixture';
  await page.getByRole('textbox', { name: 'Girdi' }).fill(text);
  for (const [name, algorithm] of [
    ['MD5', 'md5'], ['SHA-1', 'sha1'], ['SHA-256', 'sha256'], ['SHA-384', 'sha384'],
    ['SHA-512', 'sha512'], ['SHA3-256', 'sha3-256'],
  ]) {
    const item = page.locator('.cmp-digest').filter({ has: page.getByText(name, { exact: true }) });
    await expect(item.locator('.cmp-digest__value')).toHaveText(createHash(algorithm).update(text).digest('hex'));
  }
});
