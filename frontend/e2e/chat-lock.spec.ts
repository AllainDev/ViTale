import { test, expect, type Page } from '@playwright/test';

// V3-15: màn khoá theo mode — khách ⇒ ô nhập có khoá, nút gửi sang đăng nhập (từ `ed42794` không còn dòng "Đăng nhập để trò chuyện");
// tài khoản thường hết lượt ⇒ mời quét QR + hướng dẫn mở khoá (FINDINGS V4-012).
async function mock(page: Page, registered: boolean, quota: object) {
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (r) => r.fulfill(registered
    ? { status: 200, json: { id: 't1', email: 'a@b.c', fullName: 'A', isRegistered: true, hasPassword: true } }
    : { status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/chat/quota', (r) => r.fulfill({ status: 200, json: quota }));
  await page.route('**/api/v1/me/dolls', (r) => r.fulfill({ status: 200, json: { dolls: [] } }));
}

test('khách ⇒ ô nhập có khoá "Vui lòng đăng nhập…" + nút gửi sang đăng nhập', async ({ page }) => {
  await mock(page, false, { mode: 'guest_demo', limit: null, remaining: null, resetAt: null });
  await page.goto('/vi');
  const locked = 'Vui lòng đăng nhập để trò chuyện với Nàng Tấm';
  await expect(page.getByRole('textbox', { name: /câu hỏi/i })).toHaveAttribute('placeholder', locked);
  await page.getByRole('button', { name: locked, exact: true }).click();
  await page.waitForURL(/\/vi\/login\?returnTo=/);
});

test('tài khoản thường hết lượt ⇒ lớp khoá mời quét QR, không cổng "chưa có búp bê"', async ({ page }) => {
  await mock(page, true, { mode: 'member_trial', limit: 3, remaining: 0, premiumLimit: 30, resetAt: new Date(Date.now() + 3600e3).toISOString() });
  await page.goto('/vi');
  const dlg = page.getByRole('dialog', { name: 'Bạn đã hết lượt trò chuyện' });
  // Lớp khoá chờ lời chào của Nàng Tấm đọc xong + LOCK_DELAY_MS (2,5 s) ⇒ mặc định 5 s không đủ khi 3D tải nguội.
  await expect(dlg.getByRole('heading', { name: 'Bạn đã hết lượt trò chuyện' })).toBeVisible({ timeout: 15_000 });
  await expect(dlg.getByText(/Mở khoá 30 câu mỗi ngày/)).toBeVisible(); // V4-004: số từ API
  await expect(dlg.getByTestId('unlock-guide')).toBeVisible();
  // Vừa một màn hình: nút "Để sau" cuối khung nằm trong khung nhìn, không phải cuộn.
  await expect(dlg.getByRole('button', { name: 'Để sau' })).toBeInViewport();
  await page.keyboard.press('Escape');
  await expect(dlg).toBeHidden();
});
