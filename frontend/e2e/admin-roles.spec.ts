import { test, expect } from '@playwright/test';

test.describe('Admin role separation (mock API)', () => {
  test('Manager: không có menu Users + không fetch /admin/users', async ({ page }) => {
    await page.route('**/api/v1/admin/auth/me', (route) =>
      route.fulfill({
        status: 200,
        json: { id: 's1', role: 'Manager', displayName: 'M' },
      })
    );
    const usersCalled = { value: false };
    await page.route('**/api/v1/admin/users**', (route) => {
      usersCalled.value = true;
      return route.fulfill({ status: 200, json: { items: [], total: 0 } });
    });
    await page.goto('/admin');
    await expect(page.getByRole('link', { name: /Búp bê|Dolls/i })).toBeVisible();
    await expect(page.getByRole('link', { name: /Users|Người dùng/i })).toHaveCount(0);
    await page.goto('/admin/users');
    await expect(page.getByText(/Không có quyền|No permission/i)).toBeVisible();
    expect(usersCalled.value).toBe(false);
  });

  test('Admin: không có menu Búp bê', async ({ page }) => {
    await page.route('**/api/v1/admin/auth/me', (route) =>
      route.fulfill({ status: 200, json: { id: 's1', role: 'Admin', displayName: 'A' } })
    );
    await page.goto('/admin');
    await expect(page.getByRole('link', { name: /Users|Người dùng/i })).toBeVisible();
    await expect(page.getByRole('link', { name: /Búp bê|Dolls/i })).toHaveCount(0);
  });
});