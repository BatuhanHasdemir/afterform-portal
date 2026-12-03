import { defineConfig } from '@playwright/test';

const baseURL = new URL(process.env.AFTERFORM_DOTNET_URL ?? 'http://127.0.0.1:5206');
if (baseURL.hostname !== '127.0.0.1' || baseURL.protocol !== 'http:' || baseURL.pathname !== '/') {
  throw new Error('Use the dedicated loopback .NET Compose stack.');
}

export default defineConfig({
  testDir: 'tests/e2e-dotnet',
  workers: 1,
  timeout: 45_000,
  reporter: 'list',
  use: {
    baseURL: baseURL.origin,
    channel: 'chrome',
    locale: 'tr-TR',
    viewport: { width: 1280, height: 800 },
    trace: 'off',
    video: 'off',
    screenshot: 'off',
  },
});
