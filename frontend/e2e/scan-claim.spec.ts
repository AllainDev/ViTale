import { test, expect, type Page } from '@playwright/test';

const TOKEN = 'VID-ABCDE-FGHJK-MNPQR-STUVW-XYZ23-45678';
const DOLL = { productId: 'p1', slug: 'nang-tam', nameEn: 'Nang Tam', nameVi: 'Nàng Tấm', coverImageUrl: null, claimedAt: new Date().toISOString(), model: null };

/** Khách: chưa đăng nhập cho tới khi `state.registered = true`. */
async function mockGuest(page: Page, state: { registered: boolean }) {
  await page.route('**/api/v1/auth/refresh', (route) => route.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (route) => route.fulfill(state.registered
    ? { status: 200, json: { id: 't1', email: 'a@b.c', fullName: 'A', isRegistered: true, hasPassword: true } }
    : { status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
}

test.describe('Scan → claim flow (mock API)', () => {
  test('chưa đăng nhập: /scan#t=… ⇒ màn đăng nhập reason=claim, mã lưu local, xoá khỏi URL', async ({ page }) => {
    await mockGuest(page, { registered: false });
    await page.goto(`/scan#t=${TOKEN}`);
    await page.waitForURL(/\/en\/login\?reason=claim/, { waitUntil: 'commit' });
    expect(page.url()).not.toMatch(/#t=/);
    const stored = await page.evaluate(() => localStorage.getItem('vitale:pendingClaim'));
    expect(stored).toContain(TOKEN);
  });

  test('đăng nhập xong ⇒ tự mở khoá với đúng mã ⇒ vào Trợ lý 3D', async ({ page }) => {
    const state = { registered: false };
    await mockGuest(page, state);
    await page.route('**/api/v1/auth/login', (route) => { state.registered = true; return route.fulfill({ status: 200, json: { user: { fullName: 'A', hasPassword: true } } }); });
    let claimBody: { token?: string } | undefined;
    await page.route('**/api/v1/me/dolls/claim', (route) => {
      claimBody = route.request().postDataJSON();
      return route.fulfill({ status: 200, json: { alreadyOwned: false, doll: DOLL, retroactiveBonusXp: 0 } });
    });

    await page.goto(`/scan#t=${TOKEN}`);
    await page.waitForURL(/\/en\/login/);
    // Chờ hydrate xong — điền sớm thì React reset ô nhập ⇒ submit email trống.
    await page.waitForLoadState('networkidle');
    await page.getByLabel(/email address/i).fill('a@b.c');
    await page.getByLabel('Password', { exact: true }).fill('Pass123!');
    await page.locator('form button[type="submit"]').click();
    await page.waitForURL(/\/en(\?|$)/, { timeout: 20_000, waitUntil: 'commit' });
    expect(claimBody?.token).toBe(TOKEN);
    expect(await page.evaluate(() => localStorage.getItem('vitale:pendingClaim'))).toBeNull();
  });

  test('409 TOKEN_CLAIMED_BY_OTHER ⇒ câu EN, không có nút Thử lại, xoá mã chờ', async ({ page }) => {
    await mockGuest(page, { registered: true });
    await page.route('**/api/v1/me/dolls/claim', (route) =>
      route.fulfill({ status: 409, json: { errorCode: 'TOKEN_CLAIMED_BY_OTHER', message: 'Token belongs to another account.' } }));
    await page.goto(`/scan#t=${TOKEN}`);
    await expect(page.getByText('This QR code is already linked to another account.')).toBeVisible();
    await expect(page.getByRole('button', { name: /Try again|Thử lại/i })).toHaveCount(0);
    expect(await page.evaluate(() => localStorage.getItem('vitale:pendingClaim'))).toBeNull();
  });
});
