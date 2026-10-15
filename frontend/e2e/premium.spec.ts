import { test, expect, type Page } from '@playwright/test';

// V4-18: màn Premium — API giả bằng page.route (không cần backend / PayPal / SePay thật).
const CODE = 'VTLABCDEFGH';
const PIXEL = 'data:image/gif;base64,R0lGODlhAQABAAAAACw=';

async function mock(page: Page) {
  let paid = false;
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (r) => r.fulfill({
    status: 200, json: { id: 't1', email: 'a@b.c', fullName: 'A', isRegistered: true, hasPassword: true },
  }));
  await page.route('**/api/v1/chat/quota', (r) => r.fulfill({ status: 200, json: { mode: 'member_trial', limit: 5, remaining: 5, resetAt: null } }));
  await page.route('**/api/v1/me/dolls', (r) => r.fulfill({ status: 200, json: { activeDollId: null, dolls: [] } }));
  await page.route('**/api/v1/payments/offer', (r) => r.fulfill({
    status: 200,
    json: { enabled: true, priceUsd: '4.99', priceVnd: 100000, days: 30, eligible: true, reason: null, premiumUntil: null, premiumDailyLimit: 30 },
  }));
  await page.route('**/api/v1/payments/vietqr/orders', (r) => r.fulfill({
    status: 200,
    json: {
      code: CODE, amount: 100000, bankName: 'MB Bank', accountNo: '0123456789', accountName: 'NGUYEN VAN A', content: CODE,
      qrImageUrl: PIXEL, expiresAt: new Date(Date.now() + 30 * 60_000).toISOString(),
    },
  }));
  await page.route(`**/api/v1/payments/orders/${CODE}`, (r) => r.fulfill({
    status: 200,
    json: { code: CODE, provider: 'sepay', status: paid ? 'paid' : 'pending', premiumUntil: paid ? '2026-11-14T03:00:00Z' : null },
  }));
  await page.route(`**/api/v1/payments/orders/${CODE}/seen`, (r) => r.fulfill({ status: 204 }));
  return { pay: () => { paid = true; } };
}

test('đủ điều kiện ⇒ tick ô đồng ý ⇒ chuyển khoản QR ⇒ thấy mã VTL ⇒ tiền về ⇒ hiệu ứng + "Trò chuyện với Nàng Tấm"', async ({ page }) => {
  const api = await mock(page);
  await page.goto('/vi/premium');

  const qr = page.getByRole('button', { name: /Chuyển khoản QR/ });
  await expect(qr).toBeDisabled();
  await page.getByRole('checkbox', { name: /Tôi muốn dùng Premium ngay/ }).check();
  await qr.click();

  await expect(page.getByText('Giữ nguyên nội dung chuyển khoản')).toBeVisible();
  await expect(page.getByText(CODE).first()).toBeVisible();
  await expect(page).toHaveURL(new RegExp(`/vi/premium\\?qr=${CODE}$`));

  api.pay();
  await expect(page.getByTestId('premium-celebration')).toBeVisible({ timeout: 15_000 });
  await expect(page.getByRole('button', { name: 'Trò chuyện với Nàng Tấm' })).toBeVisible();
  await expect(page).toHaveURL(/\/vi\/premium$/);
});

test('tắt bán ⇒ "Premium sẽ sớm có mặt", không nút mua', async ({ page }) => {
  await mock(page);
  await page.route('**/api/v1/payments/offer', (r) => r.fulfill({
    status: 200,
    json: { enabled: false, priceUsd: '4.99', priceVnd: 100000, days: 30, eligible: false, reason: null, premiumUntil: null, premiumDailyLimit: 30 },
  }));
  await page.goto('/en/premium');
  await expect(page.getByText('Premium is coming soon')).toBeVisible();
  await expect(page.getByRole('button', { name: /PayPal/ })).toHaveCount(0);
});

test('màn hình 360 px: màn chọn và bảng QR không tràn ngang', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 740 });
  await mock(page);
  await page.goto('/vi/premium');
  const noOverflow = () => page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth);
  await page.getByRole('checkbox', { name: /Tôi muốn dùng Premium ngay/ }).check();
  expect(await noOverflow()).toBe(true);
  await page.getByRole('button', { name: /Chuyển khoản QR/ }).click();
  await expect(page.getByText('Giữ nguyên nội dung chuyển khoản')).toBeVisible();
  expect(await noOverflow()).toBe(true);
});
