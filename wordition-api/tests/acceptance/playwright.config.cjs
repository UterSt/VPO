const { defineConfig, devices } = require('@playwright/test');
const path = require('node:path');
module.exports = defineConfig({
  testDir: './ui',
  timeout: 30000,
  expect: { timeout: 7000 },
  retries: 0,
  workers: 1,
  fullyParallel: false,
  outputDir: '../../docs/lab4/evidence/ui/artifacts',
  reporter: [ ['list'], ['json', { outputFile: '../../docs/lab4/evidence/ui/results.json' }],
    ['html', { outputFolder: '../../docs/lab4/evidence/ui/report', open: 'never' }] ],
  use: { baseURL: 'http://127.0.0.1:4173', screenshot: 'only-on-failure', trace: 'off', video: 'off' },
  projects: [
    { name: 'Chromium', use: { ...devices['Desktop Chrome'] } },
    { name: 'Firefox', use: { ...devices['Desktop Firefox'] } },
    { name: 'WebKit', use: { ...devices['Desktop Safari'] } },
    { name: 'Mobile-Chromium', use: { ...devices['Pixel 7'] } }
  ],
  webServer: {
    command: 'node ../../../wordition-ui/node_modules/vite/bin/vite.js --config vite.lab.mjs',
    url: 'http://127.0.0.1:4173/login', reuseExistingServer: true,
    env: { VITE_API_URL: 'http://127.0.0.1:4173' }, timeout: 60000
  }
});
