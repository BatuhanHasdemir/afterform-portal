import { execFileSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { expect, test } from '@playwright/test';

test.use({ locale: 'en-US' });

const project = process.env.AFTERFORM_DOTNET_PROJECT ?? '';
const endpoint = new URL(process.env.AFTERFORM_DOTNET_URL ?? 'http://127.0.0.1:5253');
const app = project + '-app-1';
const database = project + '-db-1';

function docker(...args) {
  return execFileSync('docker', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
}

function owned(container, service) {
  if (!/^afterform-p3-remp4[a-f0-9]{7,10}$/.test(project)
    || endpoint.hostname !== '127.0.0.1' || !endpoint.port
    || docker('port', app, '8080/tcp') !== '127.0.0.1:' + endpoint.port)
    throw new Error('Use a dedicated Phase 4 verification stack.');
  const label = docker('inspect', '--format',
    '{{index .Config.Labels "com.docker.compose.project"}}/{{index .Config.Labels "com.docker.compose.service"}}', container);
  if (label !== project + '/' + service) throw new Error('Unexpected verification service ownership.');
}

async function disclose(page) {
  const root = page.locator('details.inspector');
  const toggle = root.locator(':scope > summary');
  await expect(toggle).toBeVisible();
  if (!(await root.evaluate((element) => element.open))) await toggle.click();
  await expect(root.getByText('EDUCATIONAL EXAMPLE', { exact: true }).first()).toBeVisible();
  return root;
}

async function postOn(page, form, operation, status) {
  const response = page.waitForResponse((reply) => new URL(reply.url()).pathname === '/api/auth/' + operation
    && reply.request().method() === 'POST' && reply.status() === status);
  await page.locator('#' + form + ' [type=submit]').click();
  await response;
}

async function createAccount(request, email, password) {
  const response = await request.get('/api/csrf');
  const csrf = (await response.json()).token;
  const seeded = await request.post('/api/auth/register', {
    headers: { 'X-CSRF-TOKEN': csrf }, data: { email, password, displayName: 'Inspector fixture' },
  });
  expect(seeded.status()).toBe(201);
}

async function fillLogin(page, email, password) {
  await page.locator('#login-email').fill(email);
  await page.locator('#login-password').fill(password);
}

async function cleanSurfaces(page, fixtures) {
  const shown = await page.locator('details.inspector').evaluate((element) => element.outerHTML);
  const storage = await page.evaluate(() => JSON.stringify([localStorage, sessionStorage]));
  for (const fixture of fixtures) expect(!shown.includes(fixture) && !storage.includes(fixture)).toBe(true);
}

test('registration and sign-in expose only public outcomes, preserve the normal role, and replay without a POST', async ({ page }) => {
  const email = randomUUID() + '@example.invalid';
  const password = randomUUID();
  const name = 'Fixture ' + randomUUID().slice(0, 8);
  let mutations = 0;
  page.on('request', (request) => { if (request.method() === 'POST') mutations++; });
  await page.goto('/register.html?next=%2F');
  let inspector = await disclose(page);
  const layout = await page.locator('.auth').evaluate((root) => {
    const form = root.querySelector('.auth__primary').getBoundingClientRect();
    const inspector = root.querySelector('.inspector').getBoundingClientRect();
    return { horizontal: inspector.left >= form.right, share: inspector.width / (inspector.width + form.width) };
  });
  expect(layout.horizontal).toBe(true);
  expect(layout.share).toBeGreaterThan(0.39);
  expect(layout.share).toBeLessThan(0.58);
  await page.locator('#register-form [type=submit]').click();
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('No HTTP request was sent');
  expect(mutations).toBe(0);

  await page.locator('#register-name').fill(name);
  await page.locator('#register-email').fill(email);
  await page.locator('#register-password').fill(password);
  await postOn(page, 'register-form', 'register', 201);
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('HTTP 201');
  await expect(page).toHaveURL(/register\.html/);
  expect((await page.request.get('/api/me')).status()).toBe(401);
  await cleanSurfaces(page, [email, password, name]);
  const preReplay = mutations;
  await inspector.getByRole('button', { name: 'Restart', exact: true }).click();
  await inspector.getByRole('button', { name: 'Next step' }).click();
  await expect(inspector.locator('[aria-current="step"]')).toBeVisible();
  expect(mutations).toBe(preReplay);
  await page.getByRole('link', { name: 'Continue', exact: true }).click();
  await page.waitForURL(/\/login\.html/);

  inspector = await disclose(page);
  await expect(inspector.locator('.inspector__timeline .inspector__origin--browser')).toHaveCount(0);
  await fillLogin(page, email, password);
  await postOn(page, 'login-form', 'login', 200);
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('HTTP 200');
  await expect(inspector.getByRole('button', { name: /application accepted the session/ })).toBeVisible();
  expect((await page.request.get('/api/me')).status()).toBe(200);
  await cleanSurfaces(page, [email, password, name]);
  await page.getByRole('link', { name: 'Continue', exact: true }).click();
  await page.waitForURL((url) => url.pathname === '/');
  await expect(page.locator('.account__name')).toHaveText(name);
  expect(mutations).toBe(2);
});

test('recovery and reset use private Local delivery with only the observed 202 and 204 in the timeline', async ({ page, request }) => {
  owned(app, 'app');
  const email = randomUUID() + '@example.invalid';
  const password = randomUUID();
  const replacement = randomUUID();
  await createAccount(request, email, password);
  await page.goto('/forgot-password.html');
  let inspector = await disclose(page);
  await page.locator('#forgot-email').fill(email);
  await postOn(page, 'forgot-form', 'forgot-password', 202);
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('HTTP 202');
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('does not disclose account existence or delivery');
  await inspector.getByRole('button', { name: /Expiry, single use and acknowledgement/ }).click();
  await inspector.getByRole('button', { name: 'Detailed view' }).click();
  const clock = inspector.getByRole('slider', { name: /Example clock/ });
  await expect(clock).toHaveAttribute('aria-valuetext', '3599 s · eligible');
  await clock.focus();
  await page.keyboard.press('End');
  await expect(clock).toHaveAttribute('aria-valuetext', '3600 s · expired');
  let link;
  await expect.poll(() => {
    const contents = docker('exec', app, 'sh', '-c',
      'for item in /var/afterform/recovery/*.mail.json; do if [ -f "$item" ]; then cat "$item"; printf "\\n"; fi; done');
    link = contents.split('\n').filter(Boolean).map((line) => JSON.parse(line)).find((row) => row.to === email)?.link;
    return typeof link === 'string';
  }).toBe(true);
  const target = new URL(link);
  if (target.origin !== new URL(page.url()).origin || target.pathname !== '/reset-password.html')
    throw new Error('Incorrect private recovery destination.');
  await page.goto(link).catch(() => { throw new Error('Could not open the private classroom recovery page.'); });
  await expect.poll(() => new URL(page.url()).search === '').toBe(true);
  inspector = await disclose(page);
  await page.locator('#reset-password').fill(replacement);
  let requests = 0;
  page.on('request', (request) => { if (request.method() === 'POST') requests++; });
  await postOn(page, 'reset-form', 'reset-password', 204);
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('HTTP 204');
  await cleanSurfaces(page, [email, password, replacement, link, target.searchParams.get('token') ?? 'unused']);
  await inspector.getByRole('button', { name: 'Restart', exact: true }).click();
  await inspector.getByRole('button', { name: 'Next step' }).click();
  expect(requests).toBe(1);
  await page.getByRole('link', { name: 'Continue', exact: true }).click();
  await page.waitForURL(/\/login\.html/);
});

test('generic sign-in failure and one real stale CSRF retry produce safe separate observations', async ({ page }) => {
  const email = randomUUID() + '@example.invalid';
  const password = randomUUID();
  const recorded = [];
  page.on('response', (response) => {
    if (new URL(response.url()).pathname === '/api/auth/login') recorded.push(response.status());
  });
  await page.goto('/login.html');
  const inspector = await disclose(page);
  await fillLogin(page, email, password);
  await postOn(page, 'login-form', 'login', 401);
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('HTTP 401');
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('operation was rejected');
  await page.context().clearCookies({ name: 'af_csrf' });
  await postOn(page, 'login-form', 'login', 401);
  await expect(inspector.locator('.inspector__lifecycle')).toContainText('HTTP 401');
  expect(recorded).toEqual([401, 400, 401]);
  await inspector.getByRole('combobox', { name: 'Scenario' }).selectOption('csrf');
  await expect(inspector.getByRole('button', { name: /tried once to refresh/ })).toBeVisible();
  await inspector.getByRole('button', { name: /Protected request outcome/ }).click();
  await expect(inspector.locator('.inspector__card')).toContainText('HTTP 400');
  await expect(inspector.locator('.inspector__card')).toContainText('failed the protection check');
  await cleanSurfaces(page, [email, password]);
});

test('sanitized server failure with real MySQL stopped is unavailable, then login UI recovers', async ({ page }) => {
  test.setTimeout(80_000);
  owned(app, 'app');
  owned(database, 'db');
  await page.goto('/login.html');
  const inspector = await disclose(page);
  await fillLogin(page, randomUUID() + '@example.invalid', randomUUID());
  try {
    docker('stop', '--time', '10', database);
    expect(docker('inspect', '--format', '{{.State.Running}}', database)).toBe('false');
    await postOn(page, 'login-form', 'login', 500);
    await expect(inspector.locator('.inspector__lifecycle')).toContainText('HTTP 500');
    await expect(inspector.locator('.inspector__lifecycle')).toContainText('outcome is unknown');
    await expect(page.locator('#login-form')).toBeVisible();
  } finally {
    docker('start', database);
    await expect.poll(async () => {
      try { return (await page.request.get('/health/ready', { timeout: 3000 })).status(); } catch { return 0; }
    }, { timeout: 25_000 }).toBe(200);
  }
});

test('keyboard, reduced motion, narrow layout and the synthetic instructor dialog remain operable', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/login.html');
  const inspector = await disclose(page);
  const noOverflow = await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth);
  expect(noOverflow).toBe(true);
  const [form, panel] = await Promise.all([page.locator('#login-form').boundingBox(), inspector.boundingBox()]);
  expect(panel.y).toBeGreaterThan(form.y + form.height);
  await expect(inspector.getByRole('button', { name: 'Play', exact: true })).toBeDisabled();

  const trace = inspector.getByRole('list', { name: 'Scenario steps' });
  await trace.getByRole('button').first().focus();
  await page.keyboard.press('End');
  await expect(trace.getByRole('button').last()).toBeFocused();
  await expect(trace.getByRole('button').last()).toHaveAttribute('aria-current', 'step');
  await page.keyboard.press('Home');
  await expect(trace.getByRole('button').first()).toBeFocused();

  const launch = inspector.getByRole('button', { name: 'Instructor view' });
  await launch.click();
  const dialog = page.getByRole('dialog', { name: 'Instructor view' });
  await expect(dialog).toBeVisible();
  await expect(dialog.getByRole('button', { name: 'Close' })).toBeFocused();
  await expect(dialog.getByText('Instructor view shows synthetic examples only.')).toBeVisible();
  await expect(dialog.locator('.inspector__timeline .inspector__origin--browser')).toHaveCount(0);
  await page.keyboard.press('Escape');
  await expect(dialog).toHaveCount(0);
  await expect(launch).toBeFocused();
});

test('the standalone CSRF lesson has independently checked HMAC and adjustable SHA-256 rounds', async ({ page }) => {
  await page.goto('/security.html#inspector');
  const inspector = await disclose(page);
  await inspector.getByRole('button', { name: /Outer SHA-256 and MAC/ }).click();
  await expect(inspector.locator('.inspector__card')).toContainText('b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7');
  await inspector.getByRole('button', { name: /SHA-256 compression rounds/ }).click();
  await inspector.getByRole('button', { name: 'Detailed view' }).click();
  const round = inspector.getByRole('slider', { name: /Compression round/ });
  await expect(round).toBeVisible();
  await round.focus();
  await page.keyboard.press('End');
  await expect(round).toHaveAttribute('aria-valuetext', '63');
  await expect(inspector.locator('.inspector__card')).toContainText('ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad');

  await inspector.getByRole('button', { name: 'Restart', exact: true }).click();
  await page.clock.install();
  await inspector.getByRole('button', { name: 'Play', exact: true }).click();
  await page.clock.runFor(1700);
  await expect(inspector.locator('.inspector__position')).toHaveText('2 / 5');
  await inspector.getByRole('button', { name: 'Pause', exact: true }).click();
  await page.clock.runFor(3200);
  await expect(inspector.locator('.inspector__position')).toHaveText('2 / 5');
});

test('a broken Inspector renderer cannot prevent the normal registration redirect', async ({ page }) => {
  const email = randomUUID() + '@example.invalid';
  await page.goto('/register.html');
  await disclose(page);
  await page.evaluate(() => {
    const replace = Element.prototype.replaceChildren;
    Element.prototype.replaceChildren = function (...children) {
      if (this.classList.contains('inspector__timeline')) throw new Error('synthetic Inspector renderer fault');
      return replace.apply(this, children);
    };
  });
  await page.locator('#register-name').fill('Render failure fixture');
  await page.locator('#register-email').fill(email);
  await page.locator('#register-password').fill(randomUUID());
  await postOn(page, 'register-form', 'register', 201);
  await page.waitForURL(/\/login\.html/);
  expect((await page.request.get('/api/me')).status()).toBe(401);
});
