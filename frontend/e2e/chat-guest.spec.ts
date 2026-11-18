import { test, expect, type Page } from '@playwright/test';

// Khách (chưa đăng nhập) hết lượt hỏi theo IP: thanh mời đăng nhập; gõ câu hỏi và Enter ⇒ sang /login?returnTo=… (không gọi API).
// 18/11: bỏ 4 chip demo.
// FINDINGS V4-005: WebKit (Windows, headless) dựng 3D bằng GL phần mềm ⇒ requestAnimationFrame rất chậm ⇒ bước chờ "stable"
// của click không xong. Chỉ WebKit bỏ qua bước chờ đó (nút đã được kiểm hiện/bật ngay trước); trình duyệt khác giữ nguyên.
const clickOpts = (browserName: string) => ({ force: browserName === 'webkit' });

async function mockGuest(page: Page) {
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  // V4-05: không phụ thuộc backend thật để biết đang là khách.
  await page.route('**/api/v1/chat/quota', (r) => r.fulfill({ json: { mode: 'guest_demo', limit: 10, remaining: 0, resetAt: null } }));
}

test.describe('Chat khách (V3-08)', () => {
  test.beforeEach(async ({ page }) => { await mockGuest(page); });

  test('hết lượt: gõ câu hỏi + Enter ⇒ sang /login (không gọi API)', async ({ page }) => {
    await page.goto('/vi');
    // Đợi quota khách tải xong (thanh hết lượt hiện) ⇒ ô nhập không còn bị dựng lại giữa lúc gõ (Mobile Safari, FINDINGS V4-005).
    await expect(page.getByTestId('guest-quota-bar')).toBeVisible();
    const input = page.getByRole('textbox', { name: /câu hỏi/i });
    await input.fill('Kể chuyện Hồ Gươm');
    await input.press('Enter');
    await page.waitForURL(/\/vi\/login\?returnTo=/, { timeout: 5000 });
    // V4-05: câu chờ lưu ở localStorage (24 giờ).
    const saved = await page.evaluate(() => localStorage.getItem('vitale:pendingChat'));
    expect(saved).toContain('Kể chuyện Hồ Gươm');
  });
});

// V4-05 (F12): sau đăng nhập KHÔNG tự gửi; thẻ "Hỏi Nàng Tấm" 1 chạm ⇒ có giọng đọc.
// 05/11: chữ không chờ giọng ⇒ hiện hết sau vài giây dù giọng còn đang đọc.
// API được giả lập (không gọi AI / TTS thật); mật khẩu dev chỉ để điền form.
test('câu chờ sau đăng nhập ⇒ thẻ Hỏi Nàng Tấm ⇒ có giọng, chữ hiện hết không chờ giọng', async ({ page, browserName }) => {
  const QUESTION = 'Kể chuyện Hồ Gươm';
  const LAST = 'Câu cuối cùng của câu chuyện dài này.';
  const ANSWER = 'Ngày xưa có một vị vua tên Lê Lợi. ' + 'Ngài nhận thanh gươm thần từ Long Vương để đánh giặc. '.repeat(6) + LAST;
  let loggedIn = false;
  let stream = 0;
  let tts = 0;

  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (r) => loggedIn
    ? r.fulfill({ json: { id: 't1', isRegistered: true, fullName: 'Dev', email: 'dev@vitale.vn', hasPassword: true } })
    : r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/login', (r) => { loggedIn = true; return r.fulfill({ json: { user: { fullName: 'Dev', hasPassword: true } } }); });
  await page.route('**/api/v1/chat/quota', (r) => r.fulfill({ json: loggedIn
    ? { mode: 'member_trial', limit: 3, remaining: 3, resetAt: null }
    : { mode: 'guest_demo', limit: 10, remaining: 0, resetAt: null } }));
  await page.route('**/api/v1/chat/stream', (r) => {
    stream++;
    return r.fulfill({
      headers: { 'Content-Type': 'text/event-stream' },
      body: `event: content\ndata: ${JSON.stringify({ delta: ANSWER })}\n\nevent: done\ndata: {}\n\n`,
    });
  });
  await page.route('**/api/v1/chat/tts', (r) => { tts++; return r.fulfill({ path: 'public/audio/greeting-vi.mp3', headers: { 'Content-Type': 'audio/mpeg' } }); });

  await page.goto('/vi');
  await expect(page.getByTestId('guest-quota-bar')).toBeVisible();
  const input = page.getByRole('textbox', { name: /câu hỏi/i });
  await input.fill(QUESTION);
  await input.press('Enter');
  await page.waitForURL(/\/vi\/login\?returnTo=/, { timeout: 5000 });

  await page.locator('#auth-email:visible').fill('dev@vitale.vn');
  await page.locator('#auth-password:visible').fill('DevPass123!');
  await page.locator('form:visible button[type="submit"]').click(clickOpts(browserName));

  await expect(page.getByText('Câu hỏi của bạn')).toBeVisible({ timeout: 10000 });
  expect(stream).toBe(0); // không tự gửi

  await page.getByRole('button', { name: 'Hỏi Nàng Tấm' }).click(clickOpts(browserName));
  await expect.poll(() => tts, { timeout: 5000 }).toBeGreaterThan(0);
  expect(stream).toBe(1);
  // ~370 ký tự: typewriter xả trong ~2 giây; giọng đọc từng câu mất lâu hơn nhiều.
  await expect(page.getByText(LAST)).toBeVisible({ timeout: 6000 });
  expect(await page.evaluate(() => localStorage.getItem('vitale:pendingChat'))).toBeNull();
});