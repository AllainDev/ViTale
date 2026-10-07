import { test, expect, type Page } from '@playwright/test';

// V3-06: URL thật /{lang}/{màn}. API khách mock — chỉ kiểm điều hướng.
async function mockGuest(page: Page) {
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
}

test.describe('Routing /en /vi (V3-06)', () => {
  test.beforeEach(async ({ page }) => { await mockGuest(page); });

  test('/ ⇒ /en (Trợ lý 3D)', async ({ page }) => {
    await page.goto('/');
    await page.waitForURL(/\/en$/);
    await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  });

  test('/ ⇒ /vi khi đã chọn VI', async ({ page }) => {
    await page.addInitScript(() => localStorage.setItem('vitale_language', 'vi'));
    await page.goto('/');
    await page.waitForURL(/\/vi$/);
  });

  test('link cũ /?screen=collections&doll=x ⇒ /en/dolls?doll=x', async ({ page }) => {
    await page.goto('/?screen=collections&doll=nang-tam');
    await page.waitForURL(/\/en\/dolls\?doll=nang-tam$/);
  });

  for (const path of ['/en/discover', '/en/dolls', '/en/passport', '/en/contact', '/en/login', '/vi/discover']) {
    test(`${path} tải trực tiếp (F5) không 404`, async ({ page }) => {
      const res = await page.goto(path);
      expect(res?.status()).toBeLessThan(400);
      await expect(page).toHaveURL(new RegExp(`${path}$`));
    });
  }

  test('đổi trang qua lại không tải lại model 3D', async ({ page }) => {
    let glb = 0;
    page.on('request', (req) => { if (req.url().includes('.glb')) glb += 1; });
    await page.goto('/en');
    await page.waitForLoadState('networkidle');
    // Headless có thể không có WebGL/model ⇒ ngoài đếm .glb, đánh dấu cửa sổ + node canvas để chứng minh không tải lại/remount.
    const hadCanvas = await page.evaluate(() => {
      (window as unknown as { __v306: number }).__v306 = 1;
      const c = document.querySelector('canvas');
      if (c) c.dataset.v306 = '1';
      return !!c;
    });
    await page.getByRole('navigation').getByRole('link').nth(1).click();
    await page.waitForURL(/\/en\/.+/);
    await page.goBack();
    await page.waitForURL(/\/en$/);
    await page.waitForLoadState('networkidle');
    expect(await page.evaluate(() => (window as unknown as { __v306?: number }).__v306)).toBe(1);
    if (hadCanvas) await expect(page.locator('canvas[data-v306="1"]')).toHaveCount(1);
    expect(glb).toBeLessThanOrEqual(1);
  });

  test('đổi ngôn ngữ giữ màn', async ({ page }) => {
    await page.goto('/en/dolls');
    await page.getByRole('button', { name: 'Switch to Vietnamese' }).click();
    await page.waitForURL(/\/vi\/dolls$/);
    await expect(page.locator('html')).toHaveAttribute('lang', 'vi');
  });
});
