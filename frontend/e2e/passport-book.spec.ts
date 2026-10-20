import { test, expect, type Page } from '@playwright/test';

// V3-13: Hộ chiếu số dạng cuốn sổ (API giả lập — không cần backend).
const PROVINCES = [
  { provinceCode: 'HN', name: 'Hà Nội', destinationCount: 3, coverThumbUrl: null,
    pins: [{ id: 'd1', name: 'Temple of Literature', latitude: 21.03, longitude: 105.84 }, { id: 'd2', name: 'B', latitude: 21, longitude: 105.8 }, { id: 'd3', name: 'C', latitude: 21, longitude: 105.8 }] },
  { provinceCode: 'HUE', name: 'Huế', destinationCount: 1, coverThumbUrl: null, pins: [{ id: 'd4', name: 'Citadel', latitude: 16.47, longitude: 107.58 }] },
];

async function mock(page: Page, loggedIn: boolean) {
  await page.route('**/api/v1/auth/profile', (r) => loggedIn
    ? r.fulfill({ status: 200, json: { id: '0199c3a1-7f2e-7b44-9a1d-12ab34cd56ef', email: 'dev@vitale.vn', fullName: 'Dev Traveler', isRegistered: true, hasPassword: true } })
    : r.fulfill({ status: 401, json: {} }));
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: {} }));
  await page.route('**/api/v1/gamification/status', (r) => r.fulfill({ status: 200, json: {
    totalXp: 120, currentLevel: 2, checkinsCount: 2, stampsUnlocked: 2, badgesEarned: 0, nextLevelXp: 300,
    stamps: [{ checkpointId: 'd1', checkpointName: 'Temple of Literature', unlockedAt: '2026-10-02T03:00:00Z', hasDollBonus: false },
      { checkpointId: 'd2', checkpointName: 'B', unlockedAt: '2026-10-03T03:00:00Z', hasDollBonus: false }],
    ownedDolls: [], memberSince: '2026-09-01T00:00:00Z', firstChatAt: null } }));
  await page.route('**/api/v1/destinations/provinces?**', (r) => r.fulfill({ status: 200, json: PROVINCES }));
  // Đăng nhập: hộ chiếu lấy MỌI điểm check-in từ all-checkpoints (FINDINGS V4-012 — mock cũ thiếu nên báo "không tải được").
  await page.route('**/api/v1/gamification/all-checkpoints', (r) => r.fulfill({ status: 200, json: {
    count: 4,
    checkpoints: PROVINCES.flatMap((p) => p.pins.map((pin) => ({
      id: pin.id, name: pin.name, nameVi: null, region: 'North', latitude: pin.latitude, longitude: pin.longitude,
      storyAssetUrl: null, isVisited: pin.id === 'd1' || pin.id === 'd2', hasDollBonus: false, regionDollOwned: false,
      provinceCode: p.provinceCode, radiusMeters: 100,
    }))),
  } }));
  await page.route('**/api/v1/destinations/provinces/HN?**', (r) => r.fulfill({ status: 200, json: {
    provinceCode: 'HN', name: 'Hà Nội', destinations: [{ id: 'd1', name: 'Temple of Literature', placeType: 'complex', latitude: 21.03, longitude: 105.84,
      radiusMeters: 400, summary: 'First university.', story: 'Quiet.', images: [] }] } }));
}

test.describe('Passport book (V3-13)', () => {
  test.beforeEach(async ({ page }) => { await page.emulateMedia({ reducedMotion: 'reduce' }); });

  test('đăng nhập: bìa → lật bằng phím → dấu son Hà Nội, bấm mở popup', async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 900 });
    await mock(page, true);
    await page.goto('/en/passport');
    const book = page.getByTestId('passport-book');
    await expect(book.getByText('DIGITAL PASSPORT')).toBeVisible();
    await expect(book.getByText('34CD56EF')).toBeVisible();
    await expect(page.getByTestId('passport-progress')).toHaveText('1/34 provinces · The North 1/15 · The Centre 0/11 · The South 0/8');

    await book.focus();
    await page.keyboard.press('ArrowRight');
    await expect(book).toHaveAttribute('aria-label', 'Page 2 of 3');
    await expect(page.locator('[data-cell="HN"]')).toHaveAttribute('data-state', 'stamped');
    await expect(page.locator('[data-cell="HN"]')).toContainText('2/3 places');
    await expect(page.locator('[data-cell="HUE"]')).toHaveAttribute('data-state', 'open');
    await expect(page.locator('[data-cell="CB"]')).toHaveAttribute('data-state', 'empty');

    await page.locator('[data-cell="HN"] button').click();
    await expect(page.getByRole('dialog')).toBeVisible();
    // Popup tỉnh giờ liệt kê các điểm (nút), không mở thẳng điểm đầu tiên (FINDINGS V4-012).
    await expect(page.getByRole('dialog').getByRole('button', { name: /Temple of Literature/ })).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(page.getByRole('dialog')).toHaveCount(0);

    await page.keyboard.press('ArrowRight');
    await expect(page.locator('[data-visa="firstStamp"]')).toHaveAttribute('data-unlocked', 'true');
    await expect(page.locator('[data-visa="metTam"]')).toHaveAttribute('data-unlocked', 'false');
  });

  test('360 px: 1 trang, mọi nút ≥ 44 px', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 780 });
    await mock(page, true);
    await page.goto('/vi/passport');
    const book = page.getByTestId('passport-book');
    await expect(book.getByText('HỘ CHIẾU SỐ')).toBeVisible();
    await expect(book).toHaveAttribute('aria-label', 'Trang 1/6');
    await page.getByRole('button', { name: 'Trang sau' }).click();
    await page.getByRole('button', { name: 'Trang sau' }).click();
    await expect(page.locator('[data-cell="HN"]')).toBeVisible();
    const buttons = page.locator('[data-testid="passport-book"] button, button[aria-label="Trang sau"], button[aria-label="Trang trước"]');
    for (const b of await buttons.all()) {
      const box = await b.boundingBox();
      if (!box) continue;
      expect(box.height).toBeGreaterThanOrEqual(44);
      expect(box.width).toBeGreaterThanOrEqual(44);
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
  });

  test('khách: bìa + trang mẫu + nút đăng nhập', async ({ page }) => {
    await mock(page, false);
    await page.goto('/en/passport');
    await expect(page.getByTestId('passport-book').getByText('DIGITAL PASSPORT')).toBeVisible();
    await expect(page.getByText('Sample page').first()).toBeVisible();
    await expect(page.getByRole('link', { name: 'Sign in' }).first()).toHaveAttribute('href', /\/en\/login\?returnTo=/);
  });
});
