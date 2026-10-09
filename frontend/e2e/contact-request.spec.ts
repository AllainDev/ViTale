import { test, expect } from '@playwright/test';

test.describe('Contact request — happy + honeypot', () => {
  test('gửi form hợp lệ ⇒ màn cảm ơn hiện mã phiếu', async ({ page }) => {
    let body: Record<string, unknown> | undefined;
    await page.route('**/api/v1/requests', async (route) => {
      body = route.request().postDataJSON();
      await route.fulfill({ status: 201, json: { code: 'VT-7K2M9Q' } });
    });
    await page.goto('/en/contact');
    await page.locator('#contact-name').fill('Nguyen Van A');
    await page.locator('#contact-email').fill('a@example.com');
    await page.locator('#contact-message').fill('I would like to ask about the dolls, thank you.');
    await page.locator('form button[type="submit"]').click();
    await expect(page.getByText('VT-7K2M9Q')).toBeVisible();
    expect(body).toMatchObject({ type: 'Other', name: 'Nguyen Van A', email: 'a@example.com', website: '' });
  });

  test('đặt hàng: chọn được búp bê từ danh sách ⇒ phiếu Order có productSlug', async ({ page }) => {
    await page.route('**/api/v1/collections', (route) => route.fulfill({ status: 200, json: [
      { id: 'd1', slug: 'nang-tam', title: 'Nang Tam', vietnameseTitle: 'Nàng Tấm', price: null, region: null, material: null, image: null,
        secondaryImage: null, subtitleEn: null, subtitleVi: null, stampText: null, productType: 'Doll', isHighlight: true },
      { id: 'x1', slug: 'eco-set', title: 'Eco gift set', vietnameseTitle: 'Set quà', price: null, region: null, material: null, image: null,
        secondaryImage: null, subtitleEn: null, subtitleVi: null, stampText: null, productType: 'GiftSet', isHighlight: false },
    ] }));
    let body: Record<string, unknown> | undefined;
    await page.route('**/api/v1/requests', async (route) => {
      body = route.request().postDataJSON();
      await route.fulfill({ status: 201, json: { code: 'VT-ORDER1' } });
    });
    await page.goto('/en/contact');
    await page.getByRole('radio', { name: /Order a doll/ }).click();
    const doll = page.locator('#contact-productSlug');
    await expect(doll.locator('option')).toHaveCount(2); // "—" + Nàng Tấm (không có set quà)
    await doll.selectOption('nang-tam');
    await page.locator('#contact-deliveryPlace').fill('Hotel Metropole, Hanoi');
    await page.locator('#contact-name').fill('Jane Doe');
    await page.locator('#contact-email').fill('jane@example.com');
    await page.locator('#contact-message').fill('Two dolls as gifts, please.');
    await page.locator('form button[type="submit"]').click();
    await expect(page.getByText('VT-ORDER1')).toBeVisible();
    expect(body).toMatchObject({ type: 'Order', productSlug: 'nang-tam', quantity: 1, deliveryPlace: 'Hotel Metropole, Hanoi' });
  });

  test('ô bẫy honeypot không nhận focus bằng Tab và bị ẩn với trình đọc màn hình', async ({ page }) => {
    await page.goto('/en/contact');
    const hp = page.locator('input[name="website"]');
    await expect(hp).toHaveAttribute('tabindex', '-1');
    await expect(hp).toHaveAttribute('aria-hidden', 'true');
  });
  test('V3-16: gửi lỗi ⇒ báo dưới nút, giữ nguyên nội dung; có link Facebook/TikTok mở tab mới', async ({ page }) => {
    let calls = 0;
    await page.route('**/api/v1/requests', async (route) => { calls++; await route.fulfill({ status: 500, json: { errorCode: 'INTERNAL' } }); });
    await page.goto('/en/contact');
    await page.locator('#contact-name').fill('Anna');
    await page.locator('#contact-email').fill('anna@example.com');
    await page.locator('#contact-message').fill('Hello, I would like to buy two dolls please.');
    await page.locator('form button[type="submit"]').click();
    await expect(page.locator('form [role="alert"]').last()).toBeVisible();
    await expect(page.locator('#contact-message')).toHaveValue('Hello, I would like to buy two dolls please.');
    expect(calls).toBe(1);
    const fb = page.getByRole('link', { name: 'ViTale on Facebook (opens in a new tab)' }).first();
    await expect(fb).toHaveAttribute('href', /facebook\.com/);
    await expect(fb).toHaveAttribute('target', '_blank');
    await expect(fb).toHaveAttribute('rel', 'noopener noreferrer');
    await expect(page.getByRole('link', { name: 'ViTale on TikTok (opens in a new tab)' }).first()).toHaveAttribute('href', /tiktok\.com\/@vitale\.stories/);
  });
});
