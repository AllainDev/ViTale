import { expect, test } from '@playwright/test';
import { mockAdminApi, staffMe } from './_staff';

// V3-20: phần giao diện của ma trận phiếu yêu cầu (phần API ở RequestsE2eMatrixTests.cs).

async function fillContact(page: import('@playwright/test').Page) {
  await page.goto('/en/contact');
  await page.locator('#contact-name').fill('Anna');
  await page.locator('#contact-email').fill('anna@example.com');
  await page.locator('#contact-message').fill('Hello, I would like to ask about the dolls.');
}

test('#7 bấm Gửi 5 lần nhanh ⇒ chỉ 1 request', async ({ page }) => {
  let calls = 0;
  await page.route('**/api/v1/requests', async (route) => {
    calls++;
    await new Promise(r => setTimeout(r, 800));
    await route.fulfill({ status: 201, json: { code: 'VT-ONCE01' } });
  });
  await fillContact(page);
  const submit = page.locator('form button[type="submit"]');
  for (let i = 0; i < 5; i++) await submit.click({ force: true, noWaitAfter: true }).catch(() => {});
  await expect(page.getByText('VT-ONCE01')).toBeVisible();
  expect(calls).toBe(1);
});

test('#7 server trả 429 ⇒ báo lỗi, giữ nội dung', async ({ page }) => {
  await page.route('**/api/v1/requests', (route) => route.fulfill({ status: 429, json: { errorCode: 'RATE_LIMITED' } }));
  await fillContact(page);
  await page.locator('form button[type="submit"]').click();
  await expect(page.locator('form [role="alert"]').last()).toBeVisible();
  await expect(page.locator('#contact-message')).toHaveValue('Hello, I would like to ask about the dolls.');
});

test('#6 nội dung độc hiện dạng chữ trong ngăn kéo admin', async ({ page }) => {
  const xss = '<img src=x onerror=alert(1)> please check';
  let alerted = false;
  page.on('dialog', d => { alerted = true; void d.dismiss(); });
  await mockAdminApi(page, staffMe('Manager'));
  await page.route('**/api/v1/admin/requests?*', r => r.fulfill({ status: 200, json: { items: [], total: 0, counts: {} } }));
  await page.route('**/api/v1/admin/requests/req-x', r => r.fulfill({ status: 200, json: {
    id: 'req-x', code: 'VT-XSS001', type: 'Other', status: 'New', name: '<b>Bad</b>', email: 'x@example.com',
    createdAt: new Date().toISOString(), updatedAt: new Date().toISOString(), ageHours: 1, contactChannel: 'email', language: 'en',
    message: xss, events: [], allowedNextStatuses: ['InProgress', 'Cancelled'],
  } }));
  await page.goto('/admin/requests?id=req-x');
  await expect(page.getByText(xss)).toBeVisible();
  await expect(page.getByText('<b>Bad</b>').first()).toBeVisible();
  await expect(page.locator('img[src="x"]')).toHaveCount(0);
  expect(alerted).toBe(false);
});

test('#3 lọc ngày gửi from/to lên API', async ({ page }) => {
  const urls: string[] = [];
  await mockAdminApi(page, staffMe('Manager'));
  await page.route('**/api/v1/admin/requests?*', r => { urls.push(r.request().url()); return r.fulfill({ status: 200, json: { items: [], total: 0, counts: {} } }); });
  await page.goto('/admin/requests');
  await page.getByLabel('Từ ngày').fill('2026-10-01');
  await page.getByLabel('Đến ngày').fill('2026-10-05');
  await expect.poll(() => urls.some(u => u.includes('from=2026-10-01') && u.includes('to=2026-10-05'))).toBe(true);
});
