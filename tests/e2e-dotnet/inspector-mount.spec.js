import { randomUUID } from 'node:crypto';
import { expect, test } from '@playwright/test';

test.use({ locale: 'en-US' });
const cases = [
  ['register', 'register-email', 'register', 201],
  ['login', 'login-email', 'login', 401],
  ['login', 'login-password', 'login', 200],
  ['forgot-password', 'forgot-email', 'forgot-password', 202],
  ['reset-password', 'reset-password', 'reset-password', 400],
];

for (const mode of ['delayed', 'unavailable']) {
  for (const [pageName, id, operation, status] of cases) {
    test(mode + ' ' + id + ' submits once', async ({ page }) => {
      const email = randomUUID() + '@example.invalid';
      const password = randomUUID();
      if (status === 200) {
        const pair = await page.request.get('/api/csrf');
        const account = await page.request.post('/api/auth/register', {
          headers: { 'X-CSRF-TOKEN': (await pair.json()).token }, data: { email, password, displayName: 'Mount fixture' },
        });
        expect(account.status()).toBe(201);
      }
      let release;
      const gate = new Promise((resolve) => { release = resolve; });
      const requested = page.waitForRequest('**/inspector/panel.js');
      await page.route('**/inspector/panel.js', async (route) => {
        await gate;
        if (mode === 'delayed') await route.continue();
        else await route.abort();
      });
      const suffix = pageName === 'reset-password' ? '?email=example%40example.invalid&token=fictional' : '';
      await page.goto('/' + pageName + '.html' + suffix, { waitUntil: 'domcontentloaded' });
      await requested;
      if (pageName === 'register') {
        await page.locator('#register-name').fill('Mount fixture');
        await page.keyboard.press('Tab');
      }
      if (id === 'login-password') await page.locator('#login-email').fill(email);
      const field = page.locator('#' + id);
      const initial = await field.elementHandle();
      const form = await field.evaluateHandle((node) => node.form);
      await field.focus();
      const value = id.endsWith('password') ? password : email;
      await page.keyboard.type(value.slice(0, 4));
      const scroll = await field.evaluate((node) => {
        node.dataset.blurs = '0';
        node.addEventListener('blur', () => node.dataset.blurs = '1', { once: true });
        return window.scrollY;
      });
      const finished = mode === 'delayed' ? page.locator('details.inspector').waitFor()
        : page.waitForEvent('requestfailed', { predicate: (req) => req.url().endsWith('/inspector/panel.js') });
      release();
      await finished;
      expect(await field.evaluate((node, refs) => node === refs.initial && node.isConnected && node.form === refs.form
        && node === document.activeElement && node.dataset.blurs === '0' && window.scrollY === refs.scroll,
      { initial, form, scroll })).toBe(true);
      if (id.endsWith('password')) expect(await field.evaluate((node) => node.selectionStart === 4 && node.selectionEnd === 4)).toBe(true);
      await page.keyboard.type(value.slice(4));
      expect(await field.evaluate((node, expected) => node.value === expected, value)).toBe(true);
      if (id.endsWith('email') && pageName !== 'forgot-password') await page.locator('#' + pageName + '-password').fill(password);
      if (mode === 'delayed') await page.locator('details.inspector > summary').click();
      let posts = 0;
      const matches = (req) => req.method() === 'POST' && new URL(req.url()).pathname === '/api/auth/' + operation;
      page.on('request', (req) => { if (matches(req)) posts++; });
      const response = page.waitForResponse((reply) => matches(reply.request()));
      await page.locator('form [type=submit]').click();
      expect((await response).status()).toBe(status);
      if (mode === 'delayed') await expect(page.locator('.inspector__lifecycle')).toContainText('HTTP ' + status);
      expect(posts).toBe(1);
    });
  }
}

test('uncached Chrome throttling preserves password editing', async ({ page, context }) => {
  const cdp = await context.newCDPSession(page);
  await cdp.send('Network.enable');
  await cdp.send('Network.setCacheDisabled', { cacheDisabled: true });
  await cdp.send('Network.emulateNetworkConditions', {
    offline: false, latency: 290, downloadThroughput: 80000, uploadThroughput: 32000, connectionType: 'cellular3g',
  });
  await page.goto('/login.html', { waitUntil: 'domcontentloaded' });
  const field = page.locator('#login-password');
  await field.focus();
  await page.keyboard.type('abcd');
  expect(await page.locator('details.inspector').count()).toBe(0);
  await field.evaluate((node) => node.setSelectionRange(1, 3));
  await page.locator('details.inspector').waitFor();
  expect(await field.evaluate((node) => document.activeElement === node && node.selectionStart === 1 && node.selectionEnd === 3)).toBe(true);
  await page.keyboard.type('Z');
  expect(await field.evaluate((node) => node.value === 'aZd')).toBe(true);
});

test('Chrome IME composition spans the mount', async ({ page, context }) => {
  const cdp = await context.newCDPSession(page);
  let release;
  const gate = new Promise((resolve) => { release = resolve; });
  await page.route('**/inspector/panel.js', async (route) => { await gate; await route.continue(); });
  await page.goto('/register.html', { waitUntil: 'domcontentloaded' });
  const field = page.locator('#register-name');
  await field.focus();
  await cdp.send('Input.imeSetComposition', { text: 'に', selectionStart: 1, selectionEnd: 1 });
  release();
  await page.locator('details.inspector').waitFor();
  await expect(field).toBeFocused();
  await cdp.send('Input.insertText', { text: '日本' });
  await expect(field).toHaveValue('日本');
});

for (const [width, scheme] of [[1365,'dark'],[390,'light'],[390,'dark'],[680,'light'],[320,'light']]) {
  test('layout ' + width + ' ' + scheme, async ({ page }) => {
    await page.setViewportSize({ width, height: 844 });
    await page.emulateMedia({ colorScheme: scheme });
    await page.goto('/login.html');
    await page.locator('details.inspector > summary').click();
    const layout = await page.locator('.auth').evaluate((host) => {
      const form = host.querySelector('.auth__primary').getBoundingClientRect();
      const panel = host.querySelector('.inspector').getBoundingClientRect();
      return { alongside: panel.left >= form.right - 1, below: panel.top >= form.bottom - 1,
        fits: document.documentElement.scrollWidth <= innerWidth };
    });
    expect(layout.fits && (width === 1365 ? layout.alongside : layout.below)).toBe(true);
    await page.getByRole('button', {name:'Instructor view'}).click();
    await expect(page.getByRole('dialog')).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(page.getByRole('button', {name:'Instructor view'})).toBeFocused();
  });
}

test('Tab across mount and disposal keeps native editing order', async ({ page }) => {
  let release;
  const gate = new Promise((resolve) => { release = resolve; });
  await page.route('**/inspector/panel.js', async (route) => { await gate; await route.continue(); });
  await page.goto('/login.html', { waitUntil: 'domcontentloaded' });
  await page.locator('#login-email').focus();
  await page.keyboard.type('example@example.invalid');
  await page.keyboard.press('Tab');
  const password = page.locator('#login-password');
  await expect(password).toBeFocused();
  await page.keyboard.type('first');
  release();
  const inspector = page.locator('details.inspector');
  await inspector.waitFor();
  await expect(password).toBeFocused();
  await inspector.evaluate((node) => node.remove());
  await page.keyboard.type('second');
  expect(await password.evaluate((node) => node.value === 'firstsecond' && document.activeElement === node)).toBe(true);
  await page.keyboard.press('Shift+Tab');
  await expect(page.locator('#login-email')).toBeFocused();
});
