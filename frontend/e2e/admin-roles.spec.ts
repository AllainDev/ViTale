import { test, expect } from '@playwright/test';
import { mockAdminApi, staffMe } from './_staff';

test.describe('Admin role separation (mock API)', () => {
  test('Manager: có menu Búp bê, không có Người dùng; mở /admin/users ⇒ màn không có quyền, không gọi API users', async ({ page }) => {
    await mockAdminApi(page, staffMe('Manager'));
    let usersCalled = false;
    await page.route('**/api/v1/admin/users**', (route) => { usersCalled = true; return route.fulfill({ status: 200, json: { items: [], total: 0 } }); });

    await page.goto('/admin/account');
    const nav = page.getByRole('navigation');
    await expect(nav.getByRole('link', { name: 'Búp bê' })).toBeVisible();
    await expect(nav.getByRole('link', { name: 'Người dùng' })).toHaveCount(0);

    await page.goto('/admin/users');
    await expect(page.getByText('Bạn không có quyền xem trang này')).toBeVisible();
    expect(usersCalled).toBe(false);
  });

  test('Admin: có Người dùng + Nhật ký lỗi, không có Búp bê', async ({ page }) => {
    await mockAdminApi(page, staffMe('Admin'));
    await page.goto('/admin/account');
    const nav = page.getByRole('navigation');
    await expect(nav.getByRole('link', { name: 'Người dùng' })).toBeVisible();
    await expect(nav.getByRole('link', { name: 'Nhật ký lỗi' })).toBeVisible();
    await expect(nav.getByRole('link', { name: 'Búp bê' })).toHaveCount(0);
  });
});
