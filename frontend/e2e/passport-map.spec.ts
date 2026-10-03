import { test, expect } from '@playwright/test';

test.describe('Passport map — 34 provinces + Hoàng Sa / Trường Sa', () => {
  test('renders 34 province markers, focuses Hanoi opens panel', async ({ page }) => {
    await page.route('**/api/v1/passport/checkpoints**', (route) =>
      route.fulfill({
        status: 200,
        json: {
          items: [
            { id: 'hn', province: 'Ha Noi', name: 'Hoan Kiem', regionId: null, visited: true },
          ],
        },
      })
    );
    await page.goto('/?screen=passport');
    await page.waitForLoadState('networkidle');
    const provinces = await page.locator('[data-province]').count();
    expect(provinces).toBeGreaterThanOrEqual(34);
    await expect(page.getByText(/Hoang Sa|Hoàng Sa/i).first()).toBeVisible();
    await expect(page.getByText(/Truong Sa|Trường Sa/i).first()).toBeVisible();

    await page.locator('[data-province="ha-noi"]').first().focus();
    await page.keyboard.press('Enter');
    await expect(page.getByTestId('region-panel')).toBeVisible({ timeout: 5_000 });
  });
});