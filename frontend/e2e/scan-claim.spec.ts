import { test, expect } from '@playwright/test';

test.describe('Scan → claim flow (mock API)', () => {
  test('chưa đăng nhập: /scan#t=… ⇒ /?screen=auth&reason=claim + pendingClaim lưu local', async ({ page }) => {
    const TOKEN = 'VID-ABCD-EFGH-JKMN';
    await page.goto(`/scan#t=${TOKEN}`);
    await page.waitForURL(/\?screen=auth&reason=claim/);
    await expect(page.locator('html')).toHaveAttribute('lang', /en|vi/);
    const stored = await page.evaluate(() => localStorage.getItem('vitale:pendingClaim'));
    expect(stored).toContain(TOKEN);
    const url = page.url();
    expect(url).not.toMatch(/#t=/);
  });

  test('mock login → claim 200 ⇒ tới /?screen=assistant', async ({ page }) => {
    const TOKEN = 'VID-ABCD-EFGH-JKMN';
    await page.route('**/api/v1/auth/login', (route) =>
      route.fulfill({ status: 200, json: { ok: true } })
    );
    await page.route('**/api/v1/auth/profile', (route) =>
      route.fulfill({
        status: 200,
        json: { id: 't1', isRegistered: true, email: 'a@b.c' },
      })
    );
    let claimBody: unknown;
    await page.route('**/api/v1/me/dolls/claim', (route) => {
      claimBody = route.request().postDataJSON();
      return route.fulfill({
        status: 200,
        json: { unlocked: true, doll: { productId: 'p1', slug: 'ha-noi', name: 'Ha Noi' }, bonusXp: 0 },
      });
    });
    await page.goto(`/scan#t=${TOKEN}`);
    await page.evaluate((t) => localStorage.setItem('vitale:pendingClaim', t), TOKEN);
    await page.reload();
    await page.getByLabel(/Email/i).first().fill('a@b.c');
    await page.getByLabel(/Mật khẩu|Password/i).first().fill('Pass123!');
    await page.getByRole('button', { name: /Sign in|Đăng nhập/i }).first().click();
    await page.waitForURL(/screen=assistant/);
    expect((claimBody as { token: string } | undefined)?.token).toBe(TOKEN);
  });

  test('mock 409 TOKEN_CLAIMED_BY_OTHER ⇒ thông báo EN, không nút Thử lại, xoá pendingClaim', async ({ page }) => {
    const TOKEN = 'VID-ABCD-EFGH-JKMN';
    await page.evaluate((t) => localStorage.setItem('vitale:pendingClaim', t), TOKEN);
    await page.route('**/api/v1/me/dolls/claim', (route) =>
      route.fulfill({
        status: 409,
        json: { errorCode: 'TOKEN_CLAIMED_BY_OTHER', message: 'belongs to another' },
      })
    );
    await page.route('**/api/v1/auth/profile', (route) =>
      route.fulfill({ status: 200, json: { id: 't1', isRegistered: true } })
    );
    await page.goto('/?screen=auth&reason=claim');
    await expect(page.locator('html')).toHaveAttribute('lang', 'en');
    await expect(page.getByText(/belongs to another/i)).toBeVisible({ timeout: 10_000 });
    await expect(page.getByRole('button', { name: /Try again|Thử lại/i })).toHaveCount(0);
    const stored = await page.evaluate(() => localStorage.getItem('vitale:pendingClaim'));
    expect(stored).toBeNull();
  });
});