import { test, expect } from '@playwright/test';

test.describe('Passport map — 34 tỉnh + Hoàng Sa / Trường Sa', () => {
  test('vẽ 34 tỉnh, có Hoàng Sa/Trường Sa; tỉnh có điểm dùng được bằng bàn phím', async ({ page }) => {
    await page.route('**/api/v1/auth/profile', (route) =>
      route.fulfill({ status: 200, json: { id: 't1', email: 'a@b.c', fullName: 'A', isRegistered: true, hasPassword: true } }));
    await page.route('**/api/v1/gamification/status', (route) => route.fulfill({ status: 200, json: {
      totalXp: 0, currentLevel: 1, checkinsCount: 0, stampsUnlocked: 0, badgesEarned: 0, nextLevelXp: 100, stamps: [], ownedDolls: [] } }));
    await page.route('**/api/v1/gamification/all-checkpoints', (route) => route.fulfill({ status: 200, json: { count: 1, checkpoints: [
      { id: 'cp1', name: 'Hoan Kiem Lake', nameVi: 'Hồ Hoàn Kiếm', region: 'North', latitude: 21.03, longitude: 105.85, storyAssetUrl: null,
        isVisited: false, hasDollBonus: false, regionDollOwned: false, provinceCode: 'HN' },
    ] } }));

    await page.goto('/?screen=passport');
    await expect(page.locator('[data-province]')).toHaveCount(34);
    await expect(page.getByText(/Hoang Sa/).first()).toBeVisible();
    await expect(page.getByText(/Truong Sa/).first()).toBeVisible();

    const hanoi = page.locator('[data-province="HN"]');
    await expect(hanoi).toHaveAttribute('role', 'button');
    await hanoi.focus();
    await page.keyboard.press('Enter');
    await expect(page.getByRole('dialog')).toBeVisible();
  });
});
