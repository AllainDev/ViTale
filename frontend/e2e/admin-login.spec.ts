import { test, expect } from '@playwright/test';

test.describe('Admin login + 2FA enroll (mock API)', () => {
  test('login → enroll → QR → 10 recovery codes → /admin/account?force=1', async ({ page }) => {
    await page.route('**/api/v1/admin/auth/login', (route) =>
      route.fulfill({ status: 200, json: { mustEnroll2fa: true } })
    );
    await page.route('**/api/v1/admin/auth/2fa/enroll', (route) =>
      route.fulfill({
        status: 200,
        json: {
          otpauthUri: 'otpauth://totp/ViTale:dev@vitale.vn?secret=ABC',
          recoveryCodes: ['r1', 'r2', 'r3', 'r4', 'r5', 'r6', 'r7', 'r8', 'r9', 'r10'],
          mustChangePassword: true,
        },
      })
    );
    await page.route('**/api/v1/admin/auth/2fa/confirm', (route) =>
      route.fulfill({ status: 200, json: { mustChangePassword: true } })
    );

    await page.goto('/admin/login');
    await page.getByLabel(/Email/i).first().fill('dev@vitale.vn');
    await page.getByLabel(/Mật khẩu|Password/i).first().fill('DevPass123!');
    await page.getByRole('button', { name: /Sign in|Đăng nhập/i }).first().click();

    await expect(page.getByText(/ABC|otpauth/i).first()).toBeVisible({ timeout: 10_000 });
    const codes = await page.getByTestId('recovery-code').allTextContents();
    expect(codes.length).toBe(10);
    await expect(page.getByRole('button', { name: /Continue|Tiếp tục/i }).first()).toBeDisabled();
    await page.getByLabel(/Saved|Lưu/i).first().check();
    await page.getByRole('button', { name: /Continue|Tiếp tục/i }).first().click();
    await page.waitForURL(/admin\/account\?force=1/);
    const ls = await page.evaluate(() => Object.keys(localStorage).join(','));
    expect(ls).not.toMatch(/admin-token|vitale_admin/i);
  });
});