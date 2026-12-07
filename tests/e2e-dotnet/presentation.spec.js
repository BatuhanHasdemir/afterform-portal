import { expect, test } from '@playwright/test';

test('Instructor can present every lesson from the standalone Security page', async ({ page }) => {
  await page.goto('/security.html#inspector');
  await page.evaluate(() => localStorage.setItem('lang', 'en'));
  await page.reload();
  const launch = page.getByRole('button', { name: 'Instructor view' });
  await launch.focus();
  await page.keyboard.press('Enter');
  const dialog = page.getByRole('dialog', { name: 'Instructor view' });
  await expect(dialog.getByRole('button', { name: 'Close' })).toBeFocused();

  const requests = [];
  page.on('request', request => {
    if (new URL(request.url()).pathname.startsWith('/api/')) requests.push(request.method());
  });
  const scenario = dialog.getByRole('combobox', { name: 'Scenario' });
  const timeline = dialog.getByRole('list', { name: 'Scenario steps' });
  const position = dialog.locator('.inspector__position');
  const card = dialog.locator('.inspector__card');
  const lessons = [
    ['registration', /Salt and password bytes/, /Fictional Identity V3 record/],
    ['login', /Salt and password bytes/, /Session authority/],
    ['recovery_request', /Recovery proof and digest/, /Expiry, single use and acknowledgement/],
    ['recovery_apply', /Recovery proof and digest/, /Password replacement and old sessions/],
    ['csrf', /Cookie, header and request context/, /Binding, lifetime and key rotation/],
    ['upload', /Transfer and compression blocks/, /SHA-256 compression rounds/],
    ['file_verification', /One changed input bit/, /SHA-256 compression rounds/],
  ];
  for (const [value, first, last] of lessons) {
    await scenario.selectOption(value);
    await expect(card.getByRole('heading').first()).toHaveText(first);
    const steps = timeline.getByRole('button');
    await steps.first().focus();
    await page.keyboard.press('End');
    await expect(steps.last()).toBeFocused();
    await expect(steps.last()).toHaveAttribute('aria-current', 'step');
    await expect(card.getByRole('heading').first()).toHaveText(last);
    await expect(timeline.locator('.inspector__origin--browser, .inspector__origin--server')).toHaveCount(0);
    await expect(timeline.locator('.inspector__origin--example')).toHaveCount(await steps.count());
    expect(await dialog.evaluate(node => node.scrollWidth <= node.clientWidth)).toBe(true);
  }

  await scenario.selectOption('csrf');
  await page.clock.install();
  const play = dialog.getByRole('button', { name: 'Play', exact: true });
  const pause = dialog.getByRole('button', { name: 'Pause', exact: true });
  await play.click();
  await page.clock.runFor(1650);
  await expect(position).toHaveText('2 / 5');
  await pause.click();
  await expect(play).toBeFocused();
  await page.clock.runFor(3300);
  await expect(position).toHaveText('2 / 5');
  await play.press('Enter');
  await page.clock.runFor(1650);
  await expect(position).toHaveText('3 / 5');
  await pause.click();
  await dialog.getByRole('button', { name: 'Previous step' }).click();
  await expect(position).toHaveText('2 / 5');
  await dialog.getByRole('button', { name: 'Next step' }).click();
  await expect(position).toHaveText('3 / 5');
  await dialog.getByRole('button', { name: 'Restart' }).click();
  await expect(position).toHaveText('1 / 5');
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await expect(play).toBeDisabled();
  await dialog.getByRole('button', { name: 'Next step' }).press('Enter');
  await expect(position).toHaveText('2 / 5');
  await page.keyboard.press('Escape');
  await expect(dialog).toHaveCount(0);
  await expect(launch).toBeFocused();
  expect(requests).toEqual([]);
});
