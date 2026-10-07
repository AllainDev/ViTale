import { nextDay } from '../dateRange';
import { shortTraceId, auditLabel } from '@/components/admin/auditLabels';
import { formatUptime } from '@/components/admin/dashboard/AdminDashboard';

describe('admin helpers (V16/V17)', () => {
  it('nextDay rolls over month/year and keeps empty', () => {
    expect(nextDay('2026-01-31')).toBe('2026-02-01');
    expect(nextDay('2026-12-31')).toBe('2027-01-01');
    expect(nextDay('')).toBe('');
  });
  it('shortTraceId = 8 hex đầu sau "00-", viết hoa', () => {
    expect(shortTraceId('00-4f2a9c1bdeadbeef0000000000000000-0123456789abcdef-01')).toBe('4F2A9C1B');
  });
  it('auditLabel falls back to the raw action', () => {
    expect(auditLabel('user.locked')).toBe('Khoá người dùng');
    expect(auditLabel('x.unknown')).toBe('x.unknown');
  });
  it('formatUptime', () => {
    expect(formatUptime(3 * 86400 + 4 * 3600 + 59)).toBe('3 ngày 4 giờ');
    expect(formatUptime(2 * 3600 + 5 * 60)).toBe('2 giờ 5 phút');
    expect(formatUptime(90)).toBe('1 phút');
  });
});
