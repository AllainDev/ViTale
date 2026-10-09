import { test, expect, type Page } from '@playwright/test';

// V3-15: màn khoá theo mode — khách ⇒ "Đăng nhập để trò chuyện"; tài khoản thường hết 5 câu ⇒ mời quét QR + hướng dẫn mở khoá.
async function mock(page: Page, registered: boolean, quota: object) {
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (r) => r.fulfill(registered
    ? { status: 200, json: { id: 't1', email: 'a@b.c', fullName: 'A', isRegistered: true, hasPassword: true } }
    : { status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/chat/quota', (r) => r.fulfill({ status: 200, json: quota }));
  await page.route('**/api/v1/me/dolls', (r) => r.fulfill({ status: 200, json: { dolls: [] } }));
}

test('khách ⇒ dòng khoá "Đăng nhập để trò chuyện" + nút sang đăng nhập', async ({ page }) => {
  await mock(page, false, { mode: 'guest_demo', limit: null, remaining: null, resetAt: null });
  await page.goto('/vi');
  await expect(page.getByText('Đăng nhập để trò chuyện', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).last().click();
  await page.waitForURL(/\/vi\/login\?returnTo=/);
});

test('tài khoản thường hết 5 câu ⇒ lớp khoá mời quét QR, không cổng "chưa có búp bê"', async ({ page }) => {
  await mock(page, true, { mode: 'member_trial', limit: 5, remaining: 0, resetAt: new Date(Date.now() + 3600e3).toISOString() });
  await page.goto('/vi');
  const dlg = page.getByRole('dialog', { name: 'Quét mã QR trên thẻ câu chuyện để trò chuyện tiếp' });
  await expect(dlg.getByRole('heading', { name: 'Quét mã QR trên thẻ câu chuyện để trò chuyện tiếp' })).toBeVisible();
  await expect(dlg.getByTestId('unlock-guide')).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(dlg).toBeHidden();
});
