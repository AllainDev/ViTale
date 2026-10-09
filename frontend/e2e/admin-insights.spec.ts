import { expect, test } from '@playwright/test';
import { mockAdminApi, staffMe } from './_staff';

// V3-19: dashboard Manager — các nhóm số liệu + link phiếu quá hạn mở đúng phiếu.
const days = Array.from({ length: 30 }, (_, i) => `2026-09-${String(i + 1).padStart(2, '0')}`);
const insights = {
  from: days[0], to: days[29],
  sales: {
    claimed: 42,
    claimsByDay: days.map((date, i) => ({ date, count: i % 5 })),
    claimsByDoll: [{ productId: 'p1', name: 'Nàng Tấm', count: 30 }, { productId: 'p2', name: 'Cô gái H’Mông', count: 12 }],
    batches: [{ id: 'b1', label: 'Lô Hội An 09', doll: 'Nàng Tấm', createdAt: days[0], issued: 200, claimed: 18, rate: 0.09, medianDaysToClaim: 6.5 }],
  },
  funnel: [
    { step: 'guide_open', sessions: 900 }, { step: 'demo_question', sessions: 420 }, { step: 'login', sessions: 160 },
    { step: 'unlock', sessions: 42 }, { step: 'chat_3', sessions: 30 },
  ],
  requests: {
    byType: [{ type: 'Contact', count: 9 }], byStatus: [{ status: 'New', count: 4 }, { status: 'Done', count: 5 }],
    medianFirstResponseHours: 5.5, over24hRate: 0.22,
    overdue: [{ id: 'req-1', code: 'VT-0042', type: 'Contact', createdAt: days[20], hoursWaiting: 51.2 }],
  },
  checkins: {
    total: 64, byProvince: [{ province: 'Quảng Nam', count: 40 }, { province: 'Hà Nội', count: 24 }],
    topCheckpoints: [{ id: 'c1', name: 'Phố cổ Hội An', count: 38 }], attempts: 80, rejected: 16,
    reasons: [{ reason: 'TOO_FAR', count: 11 }, { reason: 'LOW_ACCURACY', count: 5 }],
  },
  audience: { sessions: 900, lang: [{ key: 'en', count: 610 }, { key: 'vi', count: 290 }], country: [{ key: 'VN', count: 500 }, { key: 'US', count: 120 }], device: [{ key: 'mobile', count: 700 }, { key: 'desktop', count: 200 }] },
  chat: { byDay: days.map((date, i) => ({ date, member: 20 + i, premium: 10 + (i % 7), tokens: 150000 + i * 4000 })), dailyTokenBudget: 400000, injectionFlags: 2 },
};
const overview = {
  from: days[0], to: days[29], tokens: { generated: 500, claimed: 120, claimRate: 0.24 },
  requests: { byType: [], byStatus: [], medianFirstResponseHours: null }, checkins: { total: 0, byDay: [] }, newUsers: { total: 0, byDay: [] },
  claimsByDay: [], claimsByDoll: [], requestStatusCounts: [], topCheckpoints: [], newUsersByDay: [],
};

test('Manager dashboard: nhóm số liệu V3-19 + phiếu quá hạn', async ({ page }) => {
  await mockAdminApi(page, staffMe('Manager'));
  await page.route('**/api/v1/admin/reports/overview*', r => r.fulfill({ status: 200, json: overview }));
  await page.route('**/api/v1/admin/reports/insights*', r => r.fulfill({ status: 200, json: insights }));
  await page.goto('/admin/dashboard');

  for (const h of ['Bán hàng & lô QR', 'Phễu khách', 'Phiếu yêu cầu', 'Du lịch & check-in', 'Khách là ai', 'Chi phí chat'])
    await expect(page.getByRole('heading', { name: h })).toBeVisible();
  await expect(page.getByText('Lô Hội An 09')).toBeVisible();
  await expect(page.getByText('TOO_FAR')).toBeVisible();
  await expect(page.getByText('Người dùng mới')).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'VT-0042' })).toHaveAttribute('href', '/admin/requests?id=req-1');
  if (process.env.SHOT_DIR) await page.screenshot({ path: `${process.env.SHOT_DIR}/admin-insights.png`, fullPage: true });
});
