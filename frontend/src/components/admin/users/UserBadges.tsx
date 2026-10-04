import type { UserListItem } from '@/lib/adminUsers';

const pill = 'rounded-full px-2 py-0.5 text-[11px]';

export function UserStatusBadge({ user }: { user: Pick<UserListItem, 'isDeleted' | 'isLocked'> }) {
  if (user.isDeleted) return <span className={`${pill} bg-stone-100 text-stone-600`}>Đã xoá</span>;
  if (user.isLocked) return <span className={`${pill} bg-do-son/10 text-do-son`}>Bị khoá</span>;
  return <span className={`${pill} bg-emerald-100 text-emerald-700`}>Hoạt động</span>;
}

export function ProviderBadge({ provider }: { provider: string | null }) {
  const p = (provider ?? 'email').toLowerCase();
  const label = p === 'google' ? 'Google' : p === 'facebook' ? 'Facebook' : 'Email';
  return <span className={`${pill} bg-stone-100 text-stone-700`}>{label}</span>;
}

export function VerifiedBadge({ verified }: { verified: boolean }) {
  return verified
    ? <span className={`${pill} bg-emerald-100 text-emerald-700`}>Đã xác thực</span>
    : <span className={`${pill} bg-amber-100 text-amber-800`}>Chưa xác thực</span>;
}
