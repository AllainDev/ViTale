import type { StaffRole } from '@/lib/adminApi';

export interface AdminNavItem { href: string; label: string; icon: string; roles: StaffRole[] }

export const ADMIN_NAV: AdminNavItem[] = [
  { href: '/admin/dashboard',   label: 'Tổng quan',          icon: 'LayoutDashboard', roles: ['Admin', 'Manager'] },
  { href: '/admin/traffic',     label: 'Traffic',            icon: 'Activity',        roles: ['Admin', 'Manager'] },
  { href: '/admin/products',    label: 'Sản phẩm',           icon: 'Package',         roles: ['Manager'] },
  { href: '/admin/dolls',       label: 'Búp bê',             icon: 'Sparkles',        roles: ['Manager'] },
  { href: '/admin/models',      label: 'Model 3D',           icon: 'Box',             roles: ['Manager'] },
  { href: '/admin/requests',    label: 'Phiếu yêu cầu',     icon: 'Inbox',           roles: ['Admin', 'Manager'] },
  { href: '/admin/payments',    label: 'Thanh toán',         icon: 'Wallet',          roles: ['Manager'] },
  { href: '/admin/system/health',label: 'Sức khoẻ hệ thống', icon: 'HeartPulse',      roles: ['Admin'] },
  { href: '/admin/system/errors',label: 'Nhật ký lỗi',       icon: 'Bug',             roles: ['Admin'] },
  { href: '/admin/system/audit',label: 'Nhật ký thao tác',   icon: 'ScrollText',      roles: ['Admin'] },
  { href: '/admin/regions',     label: 'Khu vực',            icon: 'Map',             roles: ['Manager'] },
  { href: '/admin/checkpoints', label: 'Điểm check-in',      icon: 'MapPin',          roles: ['Manager'] },
  { href: '/admin/users',       label: 'Người dùng',         icon: 'Users',           roles: ['Admin'] },
  { href: '/admin/staff',       label: 'Nhân viên',          icon: 'ShieldCheck',     roles: ['Admin'] },
  { href: '/admin/account',     label: 'Tài khoản của tôi',  icon: 'UserCog',         roles: ['Admin', 'Manager'] },
];

/** Trang mặc định sau đăng nhập. */
export const HOME_BY_ROLE: Record<StaffRole, string> = { Admin: '/admin/dashboard', Manager: '/admin/dashboard' };

/** Nhãn hiển thị của role. */
export const ROLE_LABEL: Record<StaffRole, string> = { Admin: 'Quản trị kỹ thuật', Manager: 'Quản lý kinh doanh' };

/** Role được vào đường dẫn; trả null nếu đường dẫn không cần kiểm (login). Khớp tiền tố dài nhất. */
export function rolesForPath(pathname: string): StaffRole[] | null {
  if (pathname === '/admin/login') return null;
  const match = [...ADMIN_NAV]
    .sort((a, b) => b.href.length - a.href.length)
    .find(i => pathname === i.href || pathname.startsWith(i.href + '/'));
  return match ? match.roles : ['Admin', 'Manager'];
}
