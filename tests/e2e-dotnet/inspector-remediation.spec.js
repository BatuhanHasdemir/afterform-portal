import { randomUUID, pbkdf2Sync } from 'node:crypto';
import { expect, test } from '@playwright/test';

test.use({ locale: 'en-US' });

const noLive = { outcome: false, timeline: 0, card: 0, operationAttribute: false };
const publicLoginError = 'The email address or password is incorrect.';

function fixture() {
  return { email: randomUUID() + '@example.invalid', password: randomUUID(), displayName: 'Fixture ' + randomUUID() };
}

async function disclose(page) {
  const root = page.locator('details.inspector');
  const toggle = root.locator(':scope > summary');
  await expect(toggle).toBeVisible();
  if (!(await root.evaluate((node) => node.open))) await toggle.click();
  await expect(root.locator('.inspector__view')).toBeVisible();
  return root;
}

async function loginForm(page, credentials) {
  await page.locator('#login-email').fill(credentials.email);
  await page.locator('#login-password').fill(credentials.password);
}

function authResponse(page, operation, status) {
  return page.waitForResponse((response) => new URL(response.url()).pathname === '/api/auth/' + operation
    && response.request().method() === 'POST' && response.status() === status);
}

async function loginOutcome(page, root, credentials = fixture()) {
  await loginForm(page, credentials);
  const response = authResponse(page, 'login', 401);
  await page.locator('#login-form [type=submit]').click();
  await response;
  await expect(root.locator('.inspector__lifecycle')).toContainText('HTTP 401');
}

async function seed(page, account) {
  const pair = await page.request.get('/api/csrf');
  const { token } = await pair.json();
  const reply = await page.request.post('/api/auth/register', {
    headers: { 'X-CSRF-TOKEN': token }, data: account,
  });
  expect(reply.status()).toBe(201);
}

async function liveDom(root, action = 'read') {
  return root.evaluate(async (node, step) => {
    if (step === 'close') node.querySelector(':scope > summary').click();
    if (step === 'exit') window.dispatchEvent(new PageTransitionEvent('pagehide'));
    if (step === 'unmount') {
      node.remove();
      await Promise.resolve(); // The component's removal observer gets its turn.
    }
    return {
      outcome: /\bHTTP\s+[1-5]\d\d\b/.test(node.textContent),
      timeline: node.querySelectorAll('.inspector__timeline .inspector__origin--browser').length,
      card: node.querySelectorAll('.inspector__card .inspector__origin--browser').length,
      operationAttribute: Array.from(node.querySelectorAll('*')).some((item) =>
        Array.from(item.attributes).some(({ name }) => /operation-?id/i.test(name))),
    };
  }, action);
}

async function freshLogin(page) {
  await page.goto('/login.html');
  return disclose(page);
}

test('A: synchronous close removes a real 401, both timeline rows and the detail card', async ({ page }) => {
  const root = await freshLogin(page);
  await loginOutcome(page, root);
  expect(await liveDom(root)).toEqual({ ...noLive, outcome: true, timeline: 2, card: 1 });
  expect(await liveDom(root, 'close')).toEqual(noLive);
  await expect(root).not.toHaveAttribute('open', '');
});

test('B: the closed DOM stays clear after 31 virtual minutes and on reopening', async ({ page }) => {
  await page.clock.install();
  const root = await freshLogin(page);
  await loginOutcome(page, root);
  await root.locator(':scope > summary').click();
  await page.clock.fastForward(31 * 60_000);
  expect(await liveDom(root)).toEqual(noLive);
  await disclose(page);
  expect(await liveDom(root)).toEqual(noLive);
  await expect(root.getByRole('button', { name: 'Clear observation' })).toBeDisabled();
});

test('C: synchronous close removes a real duplicate registration 409', async ({ page }) => {
  const account = fixture();
  await seed(page, account);
  await page.goto('/register.html');
  const root = await disclose(page);
  await page.locator('#register-name').fill(account.displayName);
  await page.locator('#register-email').fill(account.email);
  await page.locator('#register-password').fill(account.password);
  const response = authResponse(page, 'register', 409);
  await page.locator('#register-form [type=submit]').click();
  await response;
  await expect(root.locator('.inspector__lifecycle')).toContainText('HTTP 409');
  expect(await liveDom(root)).toEqual({ ...noLive, outcome: true, timeline: 2, card: 1 });
  expect(await liveDom(root, 'close')).toEqual(noLive);
});

test('D: an open view removes real outcomes and resets replay after its retention deadline', async ({ page }) => {
  await page.clock.install();
  const root = await freshLogin(page);
  await loginOutcome(page, root);
  await page.clock.fastForward(30 * 60_000);
  expect(await liveDom(root)).toEqual(noLive);
  await expect(root.locator('.inspector__timeline [aria-current="step"]')).toContainText('Salt and password bytes');
  await expect(root.getByRole('button', { name: 'Clear observation' })).toBeDisabled();
});

/** Hold a real upstream response so the browser can change Inspector state before it arrives. */
async function holdLogin(page) {
  let release;
  const gate = new Promise((resume) => { release = resume; });
  let upstream;
  const held = new Promise((resolve, reject) => { upstream = { resolve, reject }; });
  await page.route('**/api/auth/login', async (route) => {
    try {
      const response = await route.fetch();
      upstream.resolve(response.status());
      await gate;
      await route.fulfill({ response });
    } catch {
      upstream.reject(new Error('Could not hold an upstream fixture response.'));
    }
  }, { times: 1 });
  return { release, held };
}

test('E: a pending invalid sign-in completes while the closed Inspector remains clear', async ({ page }) => {
  const root = await freshLogin(page);
  const pending = await holdLogin(page);
  await loginForm(page, fixture());
  const response = authResponse(page, 'login', 401);
  await page.locator('#login-form [type=submit]').click();
  try {
    expect(await pending.held).toBe(401);
    await expect(root.locator('.inspector__timeline .inspector__origin--browser')).toHaveCount(1);
    expect(await liveDom(root, 'close')).toEqual(noLive);
  } finally {
    pending.release();
  }
  await response;
  await expect(page.getByText(publicLoginError, { exact: true })).toBeVisible();
  expect(await liveDom(root)).toEqual(noLive);
  await disclose(page);
  expect(await liveDom(root)).toEqual(noLive);
});

test('F: replacement removes the old response while the new observation is in progress', async ({ page }) => {
  const root = await freshLogin(page);
  await loginOutcome(page, root);
  const replacement = fixture();
  await seed(page, replacement);
  const pending = await holdLogin(page);
  await loginForm(page, replacement);
  const response = authResponse(page, 'login', 200);
  await page.locator('#login-form [type=submit]').click();
  try {
    expect(await pending.held).toBe(200);
    expect(await liveDom(root)).toEqual({ ...noLive, timeline: 1, card: 1 });
    await expect(root.locator('.inspector__timeline')).not.toContainText('HTTP outcome');
  } finally {
    pending.release();
  }
  await response;
  await expect(root.locator('.inspector__lifecycle')).toContainText('HTTP 200');
  await expect(root.locator('.inspector__timeline .inspector__origin--browser')).toHaveCount(3);
});

test('G: instructor and replay stay synthetic after a live outcome and reopening', async ({ page }) => {
  const root = await freshLogin(page);
  await loginOutcome(page, root);
  let apiRequests = 0;
  page.on('request', (request) => {
    if (new URL(request.url()).pathname.startsWith('/api/')) apiRequests++;
  });
  const instructor = root.getByRole('button', { name: 'Instructor view' });
  await instructor.click();
  const modal = page.getByRole('dialog', { name: 'Instructor view' });
  await expect(modal).toContainText('Instructor view shows synthetic examples only.');
  expect(await liveDom(modal)).toEqual(noLive);
  await modal.getByRole('button', { name: 'Next step' }).click();
  await modal.getByRole('button', { name: 'Restart' }).click();
  await page.keyboard.press('Escape');
  await expect(instructor).toBeFocused();
  await root.locator(':scope > summary').focus();
  await page.keyboard.press('Enter');
  expect(await liveDom(root)).toEqual(noLive);
  await disclose(page);
  expect(await liveDom(root)).toEqual(noLive);
  expect(apiRequests).toBe(0);
});

test('H: privacy surfaces, explicit clear, page exit and detached markup are clean', async ({ page }) => {
  const root = await freshLogin(page);
  const account = fixture();
  await loginOutcome(page, root, account);
  const surfaces = async () => {
    const documentState = await root.evaluate((node) =>
      [node.textContent, node.outerHTML, JSON.stringify([localStorage, sessionStorage])]);
    return [...documentState, await root.ariaSnapshot()];
  };
  const includesFixture = (items) => items.some((surface) => Object.values(account).some((secret) => surface.includes(secret)));
  expect(includesFixture(await surfaces())).toBe(false);
  await root.getByRole('button', { name: 'Clear observation' }).click();
  await expect(root.locator('.inspector__timeline [aria-current="step"]')).toContainText('Salt and password bytes');
  expect(await liveDom(root)).toEqual(noLive);
  expect(includesFixture(await surfaces())).toBe(false);
  expect((await surfaces()).some((surface) => surface.includes('HTTP 401'))).toBe(false);
  await loginOutcome(page, root, account);
  expect(await liveDom(root, 'exit')).toEqual(noLive);
  await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })));
  await expect(root.locator('.inspector__view')).toBeVisible();
  expect(await liveDom(root)).toEqual(noLive);
  await loginOutcome(page, root, account);
  expect(await liveDom(root, 'unmount')).toEqual(noLive);
  await expect(root).toHaveCount(0);
  await page.goto('/security.html#inspector');
  expect(await liveDom(await disclose(page))).toEqual(noLive);
});

const luminance = (rgba) => rgba.slice(0, 3).map((channel) => {
  const value = channel / 255;
  return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
}).reduce((sum, value, index) => sum + value * [0.2126, 0.7152, 0.0722][index], 0);

async function menuContrast(menu) {
  const colors = await menu.evaluate((node) => {
    const style = getComputedStyle(node);
    const icon = getComputedStyle(node, '::before');
    return [style.backgroundColor, style.color, icon.borderTopColor, style.borderTopColor]
      .map((color) => color.match(/[\d.]+/g).map(Number));
  });
  expect(colors.every((channels) => channels.length === 3 || channels[3] === 1)).toBe(true);
  const [background, ...foregrounds] = colors.map(luminance);
  return foregrounds.map((other) => (Math.max(background, other) + 0.05) / (Math.min(background, other) + 0.05));
}

for (const width of [320, 390, 680]) {
  test(`Menu text, icon and boundary stay legible at ${width}px on the Security fragment`, async ({ page }) => {
    await page.setViewportSize({ width, height: 844 });
    await page.emulateMedia({ colorScheme: 'light' });
    await page.goto('/security.html#inspector');
    const menu = page.getByRole('button', { name: 'Menu', exact: true });
    await expect(menu).toBeVisible();
    const check = async (state) => {
      const [text, icon, boundary] = await menuContrast(menu);
      console.log(`Menu ${width}px ${state}: ${[text, icon, boundary].map((ratio) => ratio.toFixed(2)).join(' / ')}`);
      expect(text).toBeGreaterThanOrEqual(4.5);
      expect(icon).toBeGreaterThanOrEqual(3);
      expect(boundary).toBeGreaterThanOrEqual(3);
    };
    await check('light collapsed');
    await menu.click();
    await check('light expanded');
    if (width === 390) {
      await page.locator('.theme-switch [data-theme="dark"]').click();
      await expect(page.locator('.theme-switch [data-theme="dark"]')).toHaveAttribute('aria-pressed', 'true');
      await check('dark expanded');
      await page.evaluate(() => window.scrollTo(0, 0));
      await expect.poll(() => page.evaluate(() => window.scrollY)).toBe(0);
      await check('dark expanded at page top');
      await menu.press('Escape');
      await expect(menu).toBeFocused();
      await check('dark collapsed at page top');
      await menu.click();
      await page.locator('.theme-switch [data-theme="light"]').click();
      await expect(page.locator('.theme-switch [data-theme="light"]')).toHaveAttribute('aria-pressed', 'true');
      await check('light expanded at page top');
    }
  });
}

for (const width of [390, 1365]) {
  test(`Play and Pause preserve the same keyboard focus at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 844 });
    await page.clock.install();
    await page.goto('/security.html#inspector');
    if (width === 1365) {
      await expect(page.locator('.menu-toggle')).toBeHidden();
      await expect(page.locator('.site-nav')).toBeVisible();
    }
    const root = await disclose(page);
    const playback = root.getByRole('group', { name: 'Playback' });
    const play = playback.getByRole('button', { name: 'Play', exact: true });
    await play.focus();
    const original = await play.elementHandle();
    await page.keyboard.press('Enter');
    const pause = playback.getByRole('button', { name: 'Pause', exact: true });
    await expect(pause).toBeFocused();
    await page.clock.runFor(1700);
    await expect(pause).toBeFocused();
    await page.keyboard.press('Space');
    await expect(play).toBeFocused();
    expect(await play.evaluate((node, previous) => node === previous, original)).toBe(true);
  });
}

const localized = {
  en: { label: 'Scenario', detail: 'Detailed view', instructor: 'Instructor view', registration: 'Record (hex)',
    login: 'Ticket model', recovery: 'Example clock', reset: 'Replacement derived key DK', protocol: 'Pair model',
    sha: 'SHA-256 digest', key: 'previous key can be verified during a transition of at most one hour' },
  tr: { label: 'Senaryo', detail: 'Ayrıntılı görünüm', instructor: 'Sunum görünümü', registration: 'Kayıt (hex)',
    login: 'Oturum bileti modeli', recovery: 'Örnek saat', reset: 'Yeni türetilen anahtar DK', protocol: 'Çift modeli',
    sha: 'SHA-256 özeti', key: 'en çok bir saatlik geçiş penceresinde doğrulanabilir' },
};

for (const lang of ['en', 'tr']) {
  test(`Technical labels, the reset vector and CSRF rotation are localized in ${lang}`, async ({ page }) => {
    await page.addInitScript((locale) => localStorage.setItem('lang', locale), lang);
    await page.goto('/security.html#inspector');
    const inspector = await disclose(page);
    const copy = localized[lang];
    const select = inspector.getByRole('combobox', { name: copy.label });
    const card = inspector.locator('.inspector__card');
    const step = (index) => inspector.locator('.inspector__timeline button').nth(index);
    await inspector.getByRole('button', { name: copy.detail }).click();
    await select.selectOption('registration');
    await step(3).click();
    await expect(card.getByText(copy.registration, { exact: true })).toBeVisible();
    await select.selectOption('login');
    await step(4).click();
    await expect(card.getByText(copy.login, { exact: true })).toBeVisible();
    await select.selectOption('recovery_request');
    await step(1).click();
    await expect(card.getByRole('slider', { name: new RegExp(copy.recovery) })).toBeVisible();
    await select.selectOption('recovery_apply');
    const oldSalt = '202122232425262728292a2b2c2d2e2f';
    const newSalt = '303132333435363738393a3b3c3d3e3f';
    const independent = (password, salt) => pbkdf2Sync(password, Buffer.from(salt, 'hex'), 2, 32, 'sha512').toString('hex');
    const newDerived = independent('classroom-replacement', newSalt);
    await step(2).click();
    await expect(card).toContainText(newSalt + '00000001');
    await step(3).click();
    await expect(card).toContainText(newDerived);
    await step(4).click();
    await expect(card.getByText(copy.reset, { exact: true })).toBeVisible();
    await expect(card).toContainText(independent('classroom-original', oldSalt));
    await expect(card).toContainText(newDerived);
    await expect(card).toContainText('v = 1 → v = 2');
    await select.selectOption('csrf');
    await step(0).click();
    await expect(card.getByText(copy.protocol, { exact: true })).toBeVisible();
    await step(3).click();
    await expect(card.getByText(copy.sha, { exact: true })).toBeVisible();
    await step(4).click();
    await expect(card).toContainText(copy.key);
    await inspector.getByRole('button', { name: copy.instructor }).click();
    const modal = page.getByRole('dialog', { name: copy.instructor });
    await expect(modal.getByRole('combobox', { name: copy.label })).toHaveValue('csrf');
    expect(await liveDom(modal)).toEqual(noLive);
    const other = lang === 'en' ? 'tr' : 'en';
    await page.keyboard.press('Escape');
    await page.locator('.lang-switch [lang="' + other + '"]').click();
    await expect(inspector.getByRole('combobox', { name: localized[other].label })).toHaveValue('csrf');
    await expect(card).toContainText(localized[other].key);
  });
}
