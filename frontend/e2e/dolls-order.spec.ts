import { test, expect } from '@playwright/test';

// V3-15: "Liên hệ mua" ⇒ /{lang}/contact?type=order&doll=<slug>, form Đặt mua điền sẵn.
// Danh sách búp bê dùng dữ liệu dự phòng (Nàng Tấm) khi API trả lỗi.
test('Contact to buy ⇒ form Order điền sẵn búp bê', async ({ page }) => {
  await page.route('**/api/v1/collections**', (r) => r.fulfill({ status: 503, json: {} }));
  await page.goto('/en/dolls');
  await page.getByRole('button', { name: 'Contact to buy' }).first().click();
  await expect(page).toHaveURL(/\/en\/contact\?type=order&doll=nang-tam/);
  await expect(page.getByRole('radio', { name: 'Order a doll' })).toHaveAttribute('aria-checked', 'true');
  await expect(page.locator('#contact-message')).toHaveValue("Hi ViTale, I'd like to order Nàng Tấm.");
  await expect(page.locator('#contact-quantity')).toBeVisible();
});
