import { test, expect, type Page } from '@playwright/test';

// V3-08: khách (chưa đăng nhập) ở Trợ lý 3D thấy 3 chip câu hỏi demo, bấm chip không gọi API,
// gõ câu hỏi và Enter ⇒ sang /login?returnTo=… (không gọi API).
async function mockGuest(page: Page) {
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
}

test.describe('Chat khách (V3-08)', () => {
  test.beforeEach(async ({ page }) => { await mockGuest(page); });

  test('3 chip demo hiện, bấm không gọi /chat/*', async ({ page }) => {
    let stream = 0; let message = 0;
    page.on('request', (r) => {
      const u = r.url();
      if (u.includes('/api/v1/chat/stream')) stream++;
      if (u.includes('/api/v1/chat/message')) message++;
    });

    await page.goto('/vi');
    // Đợi quota load xong (guest_demo).
    await expect.poll(async () => stream === 0 && message === 0 && await page.evaluate(() => true)).toBe(true);
    await expect(page.getByRole('group', { name: /câu hỏi gợi ý/i })).toBeVisible();
    const chips = page.getByRole('group', { name: /câu hỏi gợi ý/i }).getByRole('button');
    await expect(chips).toHaveCount(3);
    // V3-024: chip gợi ý của lời chào không hiện cho khách (trước đây chồng lên 3 chip demo).
    await expect(page.getByText(/Phở nào ngon/i)).toHaveCount(0);
    if (process.env.SHOT_DIR) await page.screenshot({ path: `${process.env.SHOT_DIR}/guest-chips.png` });

    await chips.first().click();
    // Bóng bóng khách xuất hiện + trả lời soạn sẵn hiện dần (trong khi đợi, không có request tới chat/stream|message).
    await expect(page.locator('[data-testid="chat-message-list"], main').filter({ hasText: /Búp bê ViTale được làm như thế nào/i }).first()).toBeVisible({ timeout: 8000 });
    expect(stream).toBe(0);
    expect(message).toBe(0);
  });

  test('gõ câu hỏi + Enter ⇒ sang /login (không gọi API)', async ({ page }) => {
    await page.goto('/vi');
    const input = page.getByRole('textbox', { name: /câu hỏi/i });
    await input.fill('Kể chuyện Hồ Gươm');
    await input.press('Enter');
    await page.waitForURL(/\/vi\/login\?returnTo=/, { timeout: 5000 });
    // sessionStorage 'vitale:pendingChat' đã được lưu.
    const saved = await page.evaluate(() => sessionStorage.getItem('vitale:pendingChat'));
    expect(saved).toContain('Kể chuyện Hồ Gươm');
  });
});