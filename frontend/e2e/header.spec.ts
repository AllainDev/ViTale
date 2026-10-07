import { test, expect, type Page } from '@playwright/test';

// V3-07: header không tràn ngang / không xuống dòng ở mọi bề rộng × EN/VI; cao không đổi khi đổi ngôn ngữ.
const WIDTHS = [320, 375, 768, 1024, 1152, 1280, 1440, 1920];

async function mockGuest(page: Page) {
  await page.route('**/api/v1/auth/refresh', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
  await page.route('**/api/v1/auth/profile', (r) => r.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
}

async function headerHeight(page: Page) {
  return page.locator('header.site-header').evaluate((el) => el.getBoundingClientRect().height);
}

test.describe('Header V3-07', () => {
  test.beforeEach(async ({ page }) => { await mockGuest(page); });

  for (const width of WIDTHS) {
    test(`${width}px: không tràn, nav một dòng, cao bằng nhau EN/VI`, async ({ page }) => {
      await page.setViewportSize({ width, height: 800 });
      const heights: number[] = [];
      for (const lang of ['en', 'vi']) {
        await page.goto(`/${lang}/discover`);
        await page.waitForLoadState('networkidle');
        const ok = await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth);
        expect(ok, `${lang} tràn ngang`).toBe(true);
        // Nav hiện thì mọi mục cùng một dòng (cùng top), không nhô ra ngoài cột giữa.
        const nav = await page.evaluate(() => {
          const n = document.querySelector('header.site-header nav') as HTMLElement | null;
          if (!n || getComputedStyle(n).visibility === 'hidden') return { shown: false, oneLine: true };
          const tops = [...n.querySelectorAll('a')].map((a) => Math.round(a.getBoundingClientRect().top));
          return { shown: true, oneLine: new Set(tops).size === 1 };
        });
        expect(nav.oneLine, `${lang} nav xuống dòng`).toBe(true);
        if (!nav.shown) await expect(page.getByRole('button', { name: /menu/i })).toBeVisible();
        heights.push(await headerHeight(page));
        await page.screenshot({ path: `test-results/header/${width}-${lang}.png`, clip: { x: 0, y: 0, width, height: 80 } });
      }
      expect(heights[0]).toBe(heights[1]);
    });
  }
});
