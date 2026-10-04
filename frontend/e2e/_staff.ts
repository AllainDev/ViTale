import type { Page } from '@playwright/test';

export type Role = 'Admin' | 'Manager';

export const staffMe = (role: Role, extra: Record<string, unknown> = {}) => ({
  id: 's1', username: role.toLowerCase(), displayName: role === 'Admin' ? 'Quản trị' : 'Kinh doanh', email: null, role,
  mustChangePassword: false, totpEnabled: true, sessionExpiresAt: new Date(Date.now() + 8 * 3600_000).toISOString(), ...extra,
});

/** Chặn MỌI API admin (không cần backend thật). Route đăng ký sau sẽ thắng route này. */
export async function mockAdminApi(page: Page, me: ReturnType<typeof staffMe> | null) {
  await page.route('**/api/v1/admin/**', (route) => route.fulfill({ status: 200, json: { items: [], total: 0 } }));
  await page.route('**/api/v1/admin/auth/sessions', (route) => route.fulfill({ status: 200, json: [] }));
  await page.route('**/api/v1/admin/auth/me', (route) =>
    me ? route.fulfill({ status: 200, json: me }) : route.fulfill({ status: 401, json: { errorCode: 'UNAUTHENTICATED' } }));
}
