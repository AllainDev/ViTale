import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  globalSetup: './e2e/global-setup.ts',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  // FINDINGS V4-010: `next dev` nguội trả 500 ngẫu nhiên khi nhiều worker cùng mở trang lần đầu ⇒ 1 worker khi dùng
  // dev server tự dựng; chỉ chạy song song khi trỏ vào server có sẵn (PLAYWRIGHT_BASE_URL).
  workers: process.env.CI || !process.env.PLAYWRIGHT_BASE_URL ? 1 : undefined,

  reporter: process.env.CI
    ? [['html', { open: 'never' }], ['list'], ['github']]
    : [['html', { open: 'never' }], ['list']],

  // Thời gian tối đa cho MỘT test
  timeout: 60_000,
  expect: { timeout: 10_000 },

  use: {
    baseURL: process.env.PLAYWRIGHT_BASE_URL ?? 'http://localhost:3000',

    // MEDIUM-8: giữ lại bằng chứng khi test fail — không còn CI đỏ mà mù thông tin
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
    trace: 'retain-on-failure',

    actionTimeout: 15_000,
    navigationTimeout: 30_000,
  },

  projects: [
    { name: 'chromium',      use: { ...devices['Desktop Chrome']  } },
    { name: 'firefox',       use: { ...devices['Desktop Firefox'] } },
    { name: 'webkit',        use: { ...devices['Desktop Safari']  } },
    { name: 'Mobile Chrome', use: { ...devices['Pixel 5']         } },
    { name: 'Mobile Safari', use: { ...devices['iPhone 12']       } },
  ],

  webServer: {
    command: 'npm run dev',
    url: 'http://localhost:3000',
    reuseExistingServer: !process.env.CI,
    // `next dev` lần đầu phải biên dịch — 60s mặc định thường không đủ
    timeout: 120_000,
    stdout: 'pipe',
    stderr: 'pipe',
  },
});
