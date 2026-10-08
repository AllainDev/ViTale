import { test, expect, type Page } from '@playwright/test';

// V3-12: bản đồ điểm đến 34 tỉnh ở /{lang}/discover (API giả lập — không cần backend).
const PIXEL = 'data:image/svg+xml;utf8,' + encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="1067"><rect width="100%" height="100%" fill="#c9b48f"/></svg>');

async function mockApi(page: Page) {
  await page.route('**/api/v1/destinations/provinces?**', (route) => route.fulfill({
    status: 200,
    json: [{
      provinceCode: 'HN', name: 'Hà Nội', destinationCount: 1, coverThumbUrl: null,
      pins: [{ id: 'd1', name: 'Temple of Literature', latitude: 21.0285, longitude: 105.8355 }],
    }],
  }));
  await page.route('**/api/v1/destinations/provinces/HN?**', (route) => route.fulfill({
    status: 200,
    json: {
      provinceCode: 'HN', name: 'Hà Nội', destinations: [{
        id: 'd1', name: 'Temple of Literature', placeType: 'complex', latitude: 21.0285, longitude: 105.8355, radiusMeters: 400,
        summary: 'Vietnam’s first university.', story: 'A **quiet** courtyard.',
        images: [{ url: PIXEL, thumbUrl: null, width: 1600, height: 1067, alt: 'Gate', credit: 'Test Author', license: 'CC BY 4.0', sourceUrl: 'https://commons.wikimedia.org/wiki/File:X.jpg' }],
      }],
    },
  }));
}

async function openSection(page: Page) {
  await page.goto('/en/discover');
  const map = page.getByTestId('destination-map');
  await map.scrollIntoViewIfNeeded();
  await expect(page.locator('[data-province]')).toHaveCount(34);
  return map;
}

test.describe('Destinations map (V3-12)', () => {
  test.beforeEach(async ({ page }) => { await page.emulateMedia({ reducedMotion: 'reduce' }); await mockApi(page); });

  test('không còn danh sách; bấm tỉnh có dữ liệu ⇒ popup có ảnh; Esc đóng', async ({ page }) => {
    await openSection(page);
    await expect(page.locator('#jn-map [aria-expanded]')).toHaveCount(0);
    await expect(page.getByText(/Hoang Sa Archipelago/)).toBeVisible();
    await expect(page.getByText(/Truong Sa Archipelago/)).toBeVisible();

    const hn = page.locator('[data-province="HN"]');
    await expect(hn).toHaveAttribute('role', 'button');
    await hn.focus();
    await page.keyboard.press('Enter');
    const dialog = page.getByRole('dialog');
    await expect(dialog).toBeVisible();
    await expect(dialog.getByRole('tab', { name: 'Photos' })).toHaveAttribute('aria-selected', 'true');
    await expect(dialog.locator('img[alt="Gate"]')).toBeVisible();
    await expect(dialog.getByText(/Test Author · CC BY 4.0/)).toBeVisible();

    await page.keyboard.press('Escape');
    await expect(dialog).toBeHidden();
  });

  test('tỉnh không có dữ liệu ⇒ không bấm được', async ({ page }) => {
    await openSection(page);
    const hue = page.locator('[data-province="HUE"]');
    await expect(hue).not.toHaveAttribute('role', 'button');
    await hue.click({ force: true });
    await expect(page.getByRole('dialog')).toHaveCount(0);
  });

  test('mobile 375 px: bấm ghim điểm đến ở Hà Nội mở popup', async ({ page }) => {
    await page.setViewportSize({ width: 375, height: 812 });
    await openSection(page);
    await page.locator('[data-pin="d1"]').click({ force: true });
    await expect(page.getByRole('dialog')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Temple of Literature' })).toBeVisible();
  });
});
