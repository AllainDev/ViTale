import { test, expect } from '@playwright/test';

test.describe('Contact request — happy + honeypot', () => {
  test('gửi form hợp lệ ⇒ màn cảm ơn hiện mã phiếu', async ({ page }) => {
    let body: Record<string, unknown> | undefined;
    await page.route('**/api/v1/requests', async (route) => {
      body = route.request().postDataJSON();
      await route.fulfill({ status: 201, json: { code: 'VT-7K2M9Q' } });
    });
    await page.goto('/?screen=contact');
    await page.locator('#contact-name').fill('Nguyen Van A');
    await page.locator('#contact-email').fill('a@example.com');
    await page.locator('#contact-message').fill('I would like to ask about the dolls, thank you.');
    await page.locator('form button[type="submit"]').click();
    await expect(page.getByText('VT-7K2M9Q')).toBeVisible();
    expect(body).toMatchObject({ type: 'Other', name: 'Nguyen Van A', email: 'a@example.com', website: '' });
  });

  test('ô bẫy honeypot không nhận focus bằng Tab và bị ẩn với trình đọc màn hình', async ({ page }) => {
    await page.goto('/?screen=contact');
    const hp = page.locator('input[name="website"]');
    await expect(hp).toHaveAttribute('tabindex', '-1');
    await expect(hp).toHaveAttribute('aria-hidden', 'true');
  });
});
