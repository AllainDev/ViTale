import { expect, test } from '@playwright/test';
import { mockAdminApi, staffMe } from './_staff';

// V3-21: trang Sức khoẻ hệ thống — mục đỏ lên đầu, sparkline, đo ngay; Manager không có menu.
const now = new Date().toISOString();
const hist = (v: number[]) => v.map((x, i) => ({ t: new Date(Date.now() - (v.length - i) * 600_000).toISOString(), status: 'ok', v: x }));
const detail = {
  updatedAt: now, overall: 'crit',
  items: [
    { key: 'cloudrun', title: 'Backend (Cloud Run)', status: 'crit', summary: '1.000 request/giờ, 5xx 6%, p95 2300 ms, 3 instance, RAM 82%', metrics: {}, primary: 2300 },
    { key: 'neon', title: 'Cơ sở dữ liệu (Neon)', status: 'warn', summary: '760 MB / 1024 MB (74,2%), SELECT 1 = 12 ms, 4 kết nối', metrics: {}, primary: 74.2, lines: ['chat_messages: 410 MB', 'analytics_events: 120 MB'] },
    { key: 'cloudrun_quota', title: 'Hạn mức free Cloud Run (tháng này)', status: 'ok', summary: 'Request 12%, vCPU-giây 30%, GiB-giây 8% của free tier', metrics: {}, primary: 30 },
    { key: 'cloudflare', title: 'Proxy Cloudflare', status: 'skip', summary: 'Chưa đặt CF_ANALYTICS_TOKEN / CF_ACCOUNT_ID.', metrics: {} },
  ],
  history: { cloudrun: hist([400, 450, 900, 1600, 2300]), neon: hist([70, 71, 72, 74]) },
  live: { gcHeapMb: 84.2, workingSetMb: 210, threadPoolQueue: 0, threadPoolBusy: 2, errorsPerMinute: 0.3, uptimeSeconds: 3600, dbLatencyMs: 11, status: 'ok' },
};

test('Admin: sức khoẻ hệ thống — đỏ trước, đo ngay', async ({ page }) => {
  let measured = 0;
  await mockAdminApi(page, staffMe('Admin'));
  await page.route('**/api/v1/admin/system/health/detail', r => r.fulfill({ status: 200, json: detail }));
  await page.route('**/api/v1/admin/system/health/snapshot', r => { measured++; return r.fulfill({ status: 200, json: { createdAt: now, overall: 'crit' } }); });
  await page.goto('/admin/system/health');

  await expect(page.getByRole('heading', { name: 'Sức khoẻ hệ thống', level: 1 })).toBeVisible();
  await expect(page.getByText('Tổng thể: Nguy cấp')).toBeVisible();
  const cards = page.locator('article');
  await expect(cards.first()).toHaveAccessibleName('Backend (Cloud Run)');
  await expect(page.getByText('chat_messages: 410 MB')).toBeVisible();
  await expect(page.locator('article svg polyline')).toHaveCount(2);
  await page.getByRole('button', { name: 'Đo ngay' }).click();
  await expect.poll(() => measured).toBe(1);
  if (process.env.SHOT_DIR) await page.screenshot({ path: `${process.env.SHOT_DIR}/admin-health.png`, fullPage: true });
});

test('Manager: không thấy menu Sức khoẻ hệ thống', async ({ page }) => {
  await mockAdminApi(page, staffMe('Manager'));
  await page.goto('/admin/dashboard');
  await expect(page.getByRole('link', { name: 'Phiếu yêu cầu' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Sức khoẻ hệ thống' })).toHaveCount(0);
});
