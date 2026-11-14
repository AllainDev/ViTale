import { ADMIN_NAV, rolesForPath } from '../adminNav';

describe('rolesForPath', () => {
  it('/admin/accounts chỉ Admin', () => {
    expect(rolesForPath('/admin/users')).toEqual(['Admin']);
  });

  it('/admin/account (không s) cho cả hai role — không nhầm với /admin/users', () => {
    expect(rolesForPath('/admin/account')).toEqual(['Admin', 'Manager']);
  });

  it('trang con khớp tiền tố: /admin/products/abc chỉ Manager', () => {
    expect(rolesForPath('/admin/products/abc')).toEqual(['Manager']);
  });

  it('/admin/login không cần kiểm', () => {
    expect(rolesForPath('/admin/login')).toBeNull();
  });

  it('đường dẫn lạ cho cả hai role', () => {
    expect(rolesForPath('/admin/unknown')).toEqual(['Admin', 'Manager']);
  });

  it('V4-20: Thanh toán chỉ Manager thấy', () => {
    expect(rolesForPath('/admin/payments')).toEqual(['Manager']);
    expect(ADMIN_NAV.filter(i => i.roles.includes('Manager')).map(i => i.href)).toContain('/admin/payments');
    expect(ADMIN_NAV.filter(i => i.roles.includes('Admin')).map(i => i.href)).not.toContain('/admin/payments');
  });

  it('menu Admin chỉ có Tổng quan, Người dùng, Tài khoản của tôi', () => {
    expect(ADMIN_NAV.filter(i => i.roles.includes('Admin')).map(i => i.href))
      .toEqual(['/admin/dashboard', '/admin/traffic', '/admin/requests', '/admin/system/health', '/admin/system/errors', '/admin/system/audit', '/admin/users', '/admin/staff', '/admin/account']);
  });
});
