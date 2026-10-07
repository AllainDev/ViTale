import { test, expect } from '@playwright/test';
import { mockAdminApi, staffMe } from './_staff';

test.describe('Admin login + 2FA enroll (mock API)', () => {
  test('login → enroll QR → 10 mã khôi phục → /admin/account?force=1', async ({ page }) => {
    const me = staffMe('Manager', { mustChangePassword: true });
    let loggedIn = false;
    await mockAdminApi(page, null);
    await page.route('**/api/v1/admin/auth/me', (route) =>
      loggedIn ? route.fulfill({ status: 200, json: me }) : route.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
    let loginBody: Record<string, unknown> | undefined;
    await page.route('**/api/v1/admin/auth/login', (route) => {
      loginBody = route.request().postDataJSON();
      return route.fulfill({ status: 200, json: { step: 'enroll', challengeId: 'c1', otpauthUri: 'otpauth://totp/ViTale:manager?secret=ABCDEFGHIJKLMNOP', secret: 'ABCDEFGHIJKLMNOP' } });
    });
    let enrollBody: Record<string, unknown> | undefined;
    const codes = Array.from({ length: 10 }, (_, i) => `R${i}-AAAA-BBBB`);
    await page.route('**/api/v1/admin/auth/enroll', (route) => {
      enrollBody = route.request().postDataJSON();
      loggedIn = true;
      return route.fulfill({ status: 200, json: { me, recoveryCodes: codes } });
    });

    await page.goto('/admin/login');
    await page.getByLabel('Tên đăng nhập').fill('manager');
    await page.getByLabel('Mật khẩu', { exact: true }).fill('Some-Password-123');
    await page.getByRole('button', { name: /Đăng nhập|Tiếp tục/ }).first().click();

    await expect(page.getByText('ABCD EFGH IJKL MNOP')).toBeVisible();
    expect(loginBody).toEqual({ username: 'manager', password: 'Some-Password-123' });
    await page.getByLabel('Mã 6 số').fill('123456'); // đủ 6 số ⇒ tự gửi
    await expect(page.getByTestId('recovery-code')).toHaveCount(10);
    expect(enrollBody).toEqual({ challengeId: 'c1', code: '123456' });

    const next = page.getByRole('button', { name: 'Tiếp tục' });
    await expect(next).toBeDisabled();
    await page.getByLabel(/Tôi đã cất các mã này/).check();
    await next.click();
    await page.waitForURL(/\/admin\/account\?force=1/);
    const keys = await page.evaluate(() => Object.keys(localStorage).join(','));
    expect(keys).not.toMatch(/admin|staff/i);
  });
});
