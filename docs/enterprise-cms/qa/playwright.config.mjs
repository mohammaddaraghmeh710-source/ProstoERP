import { defineConfig } from '@playwright/test';

const baseURL = new URL(process.env.CMS_QA_URL || 'http://localhost:52219');
if (!['localhost', '127.0.0.1', '[::1]'].includes(baseURL.hostname)) {
  throw new Error('CMS QA requires an approved loopback site.');
}
export default defineConfig({
  testMatch: 'cms.spec.mjs',
  reporter: [['list'], ['html', { open: 'never' }]],
  use: { baseURL: baseURL.origin, storageState: process.env.CMS_QA_STORAGE_STATE, reducedMotion: 'reduce' },
});
