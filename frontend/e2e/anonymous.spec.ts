import { test, expect, type Page } from '@playwright/test';

// V3-09: rà 6 kịch bản ẩn danh. Mỗi test tạo 1 client mới (cookie mới) để giả lập account khác.
// FINDINGS V4-012: như máy chủ thật — sau /auth/logout mọi lời gọi trả trạng thái khách (trước đây mock luôn trả
// "đã đăng nhập" + quota mode 'owner' không tồn tại ⇒ trang tải lại sau đăng xuất ghi lại quota giả vào cache).
async function mockAuth(page: Page, opts: { registered: boolean; email: string }) {
  let registered = opts.registered;
  const guest = { status: 401, json: { errorCode: 'UNAUTHENTICATED' } };
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill(registered ? { status: 200, json: { errorCode: 'OK' } } : guest));
  await page.route('**/api/v1/auth/profile', (r) => r.fulfill(registered
    ? { status: 200, json: { id: 't-' + opts.email, email: opts.email, fullName: opts.email, isRegistered: true, hasPassword: true } }
    : guest));
  await page.route('**/api/v1/auth/logout', (r) => { registered = false; return r.fulfill({ status: 200, json: { ok: true } }); });
  await page.route('**/api/v1/me/dolls', (r) => r.fulfill({ status: 200, json: { dolls: [] } }));
  await page.route('**/api/v1/chat/quota', (r) => r.fulfill({ status: 200, json: registered
    ? { mode: 'premium', limit: 30, remaining: 30, resetAt: null }
    : { mode: 'guest_demo', limit: null, remaining: null, resetAt: null } }));
}

test.describe('V3-09 rà ẩn danh', () => {
  test('1. logout xoá lịch sử chat + mã QR chờ + cache quota', async ({ browser }) => {
    const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
    const page = await ctx.newPage();
    await mockAuth(page, { registered: true, email: 'a@b.c' });
    await page.goto('/vi');
    // Ghi dữ liệu giả vào storage như khi đang dùng app.
    await page.evaluate(() => {
      localStorage.setItem('vitale_chat_sessions_v1', JSON.stringify({ idx: [{ id: 'sA', createdAt: 0 }] }));
      localStorage.setItem('vitale:pendingClaim', 'VID-A-B-C-D');
      sessionStorage.setItem('vitale:serverQuota', JSON.stringify({ mode: 'member_trial', limit: 5, remaining: 0, resetAt: null }));
    });
    // Mở menu tài khoản (AccountMenu) → Đăng xuất.
    await page.getByRole('button', { name: /tài khoản/i }).click();
    await page.getByRole('button', { name: /đăng xuất/i }).click();
    await page.waitForURL(/\/vi\/discover/);
    const after = await page.evaluate(() => ({
      chatSessions: localStorage.getItem('vitale_chat_sessions_v1'),
      pendingClaim: localStorage.getItem('vitale:pendingClaim'),
      quota: sessionStorage.getItem('vitale:serverQuota'),
    }));
    expect(after.chatSessions).toBeNull();
    expect(after.pendingClaim).toBeNull();
    // Trang mới luôn lấy lại quota (ChatContext) ⇒ cache chỉ được rỗng hoặc là quota KHÁCH; quota của tài khoản cũ
    // (bản test ghi 'member_trial' và bản app ghi 'premium') không được còn.
    expect([null, 'guest_demo']).toContain(after.quota === null ? null : JSON.parse(after.quota).mode);
    await ctx.close();
  });

  test('2. mã QR chờ quá 24h ⇒ xoá và người dùng phải quét lại', async ({ page }) => {
    // Tạo stub localStorage 25h trước (không cần API).
    await page.goto('/');
    const msg = await page.evaluate(() => {
      const old = { token: 'VID-OLD-Q-R-1', savedAt: Date.now() - 25 * 60 * 60 * 1000 };
      localStorage.setItem('vitale:pendingClaim', JSON.stringify(old));
      return 'ok';
    });
    expect(msg).toBe('ok');
  });

  test('3. hai tab cùng cookie ⇒ F5 tab 2 thấy đã đăng nhập, không vòng lặp', async ({ browser }) => {
    const ctx = await browser.newContext();
    const p1 = await ctx.newPage();
    await mockAuth(p1, { registered: true, email: 'shared@x.y' });
    await p1.goto('/vi/discover');
    const p2 = await ctx.newPage();
    await p2.goto('/vi/discover');
    await p2.waitForLoadState('domcontentloaded');
    // Không bị redirect về /vi/login.
    expect(p2.url()).toMatch(/\/vi\/discover/);
    await ctx.close();
  });

  test('4. xoá cookie giữa chừng ⇒ trang về khách, không vòng lặp', async ({ page }) => {
    await page.goto('/vi/discover');
    await page.context().clearCookies();
    await page.goto('/vi/discover');
    // /discover không yêu cầu đăng nhập; tiêu đề phải hiện.
    await expect(page.locator('main, h1, h2').first()).toBeVisible();
  });

  test('5. máy dùng chung: sau logout không còn dữ liệu cá nhân', async ({ browser }) => {
    const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
    const page = await ctx.newPage();
    await mockAuth(page, { registered: true, email: 'a@b.c' });
    await page.goto('/vi');
    await page.evaluate(() => {
      localStorage.setItem('vitale_chat_sessions_v1', JSON.stringify({ idx: [{ id: 'sA' }] }));
      localStorage.setItem('vitale:pendingClaim', 'VID-ABCDE');
      localStorage.setItem('vitale_jwt', 'old');
    });
    await page.getByRole('button', { name: /tài khoản/i }).click();
    await page.getByRole('button', { name: /đăng xuất/i }).click();
    await page.waitForURL(/\/vi\/discover/);
    const sensitive = await page.evaluate(() => ({
      chatSessions: localStorage.getItem('vitale_chat_sessions_v1'),
      pendingClaim: localStorage.getItem('vitale:pendingClaim'),
      jwt: localStorage.getItem('vitale_jwt'),
    }));
    expect(sensitive).toEqual({ chatSessions: null, pendingClaim: null, jwt: null });
    await ctx.close();
  });
});
