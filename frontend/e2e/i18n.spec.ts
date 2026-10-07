import { test, expect } from '@playwright/test';

test.describe('i18n + lang persistence + 375px no horizontal scroll', () => {
  test('default lang is English and persists after reload', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('html')).toHaveAttribute('lang', 'en');
    const langButton = page.getByRole('button', { name: 'Switch to Vietnamese' });
    await langButton.click();
    await expect(page.locator('html')).toHaveAttribute('lang', 'vi');
    await page.reload();
    await expect(page.locator('html')).toHaveAttribute('lang', 'vi');
  });

  for (const screen of ['collections', 'assistant']) {
    test(`375px: ${screen} không cuộn ngang`, async ({ page }) => {
      await page.setViewportSize({ width: 375, height: 667 });
      await page.goto(`/?screen=${screen}`);
      await page.waitForLoadState('networkidle');
      const overflow = await page.evaluate(() =>
        document.documentElement.scrollWidth <= 375
      );
      expect(overflow).toBe(true);
    });
  }
});