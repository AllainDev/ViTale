import { test, expect } from '@playwright/test';

// Màn hình sản phẩm là một ActiveScreen trên trang chủ (CanvasWrapper đọc ?screen=),
// không phải route riêng — xem TASK-20 Bước 3.2, phương án B.
const PRODUCTS_URL = '/?screen=collections';

test.describe('ViTale Showcase E2E Integration', () => {
  test('hiển thị danh sách sản phẩm lấy từ backend', async ({ page }) => {
    // Chờ ĐÚNG lời gọi API thay vì chờ mù theo thời gian.
    // waitForResponse phải được đăng ký TRƯỚC goto, nếu không sẽ lỡ response.
    const productsResponse = page.waitForResponse(
      (resp) => resp.url().includes('/api/v1/collections') && resp.status() === 200,
      { timeout: 30_000 }
    );

    await page.goto(PRODUCTS_URL);

    const response = await productsResponse;
    const all = await response.json();
    expect(Array.isArray(all)).toBe(true);
    // Trang Búp bê chỉ hiện sản phẩm loại Doll (DollsScreen lọc productType === 'Doll').
    const products = (all as { productType?: string }[]).filter((p) => p.productType === 'Doll');

    await expect(page).toHaveTitle(/ViTale/);

    const header = page.getByRole('heading', { name: /Meet the dolls|Gặp gỡ các nàng búp bê/i });
    await expect(header).toBeVisible();

    // Selector ổn định thay cho class Tailwind
    const productCards = page.getByTestId('product-card');

    if (products.length === 0) {
      // Canvas.tsx: API trả mảng rỗng ⇒ dùng danh mục tĩnh ALL_PRODUCTS, nên vẫn phải có thẻ.
      await expect(productCards.first()).toBeVisible();
      return;
    }

    await expect(productCards).toHaveCount(products.length);
    await expect(productCards.first()).toBeVisible();

    // Giá (₫…) hoặc "Price on request" khi búp bê chưa niêm yết giá — khách mua qua trang Liên hệ.
    await expect(productCards.first().getByTestId('product-price'))
      .toContainText(/₫|VND|\d|Price on request|Liên hệ để biết giá/);
  });

  test('hiển thị được trên màn hình điện thoại', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto(PRODUCTS_URL);

    await expect(page.getByRole('heading', { name: /Meet the dolls|Gặp gỡ các nàng búp bê/i })).toBeVisible();
    await expect(page.getByTestId('product-card').first()).toBeVisible();

    // Không được tràn ngang trên mobile
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth + 1
    );
    expect(overflow, 'trang không được cuộn ngang trên mobile').toBe(false);
  });
});
