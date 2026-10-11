'use client';

import { useEffect, useId, useRef, useState, type CSSProperties } from 'react';
import { ChevronDown, LogOut, QrCode, User as UserIcon } from 'lucide-react';
import type { User } from '../../context/AuthContext';

/** Nút tài khoản + menu thả xuống (Hồ sơ · Quét QR búp bê · Đăng xuất). Đóng khi bấm ra ngoài hoặc Esc. */
export interface AccountMenuLabels {
  accountMenu: string;
  myProfile: string;
  scanDoll: string;
  logout: string;
}

export interface AccountMenuProps {
  user: User;
  labels: AccountMenuLabels;
  onOpenProfile: () => void;
  onScanDoll: () => void;
  onLogout: () => void;
}

/** Ảnh mặc định khi chưa có ảnh đại diện: bóng đầu + vai trên nền kem. */
export function DefaultAvatar({ className, style }: { className?: string; style?: CSSProperties }) {
  return (
    <svg viewBox="0 0 64 64" aria-hidden="true" className={className} style={style}>
      <rect width="64" height="64" fill="#EDE4D3" />
      <circle cx="32" cy="25" r="11" fill="#B9A88E" />
      <path d="M12 60c2-12 10-18 20-18s18 6 20 18z" fill="#B9A88E" />
    </svg>
  );
}

export function AccountAvatar({ user, size = 28 }: { user: User; size?: number }) {
  if (user.avatar) {
    return (
      // eslint-disable-next-line @next/next/no-img-element -- ảnh đại diện trên R2, khung nhỏ
      <img src={user.avatar} alt="" width={size} height={size} className="shrink-0 rounded-full object-cover" style={{ width: size, height: size }} />
    );
  }
  return <DefaultAvatar className="shrink-0 overflow-hidden rounded-full" style={{ width: size, height: size }} />;
}

export function displayName(user: User): string {
  return user.fullName?.trim() || user.email.split('@')[0];
}

export function AccountMenu({ user, labels, onOpenProfile, onScanDoll, onLogout }: AccountMenuProps) {
  const [open, setOpen] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);
  const buttonRef = useRef<HTMLButtonElement>(null);
  const menuId = useId();

  useEffect(() => {
    if (!open) return;
    const onPointer = (e: PointerEvent) => {
      if (rootRef.current && !rootRef.current.contains(e.target as Node)) setOpen(false);
    };
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        setOpen(false);
        buttonRef.current?.focus();
      }
    };
    document.addEventListener('pointerdown', onPointer);
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('pointerdown', onPointer);
      document.removeEventListener('keydown', onKey);
    };
  }, [open]);

  const choose = (fn: () => void) => () => {
    setOpen(false);
    fn();
  };

  const itemBase = 'flex min-h-11 w-full items-center gap-3 px-4 text-left text-base hover:bg-hong-nhat';
  const itemClass = `${itemBase} text-muc`;

  return (
    <div ref={rootRef} className="relative">
      <button
        ref={buttonRef}
        type="button"
        aria-haspopup="true"
        aria-expanded={open}
        aria-controls={menuId}
        aria-label={`${labels.accountMenu}: ${displayName(user)}`}
        onClick={() => setOpen((v) => !v)}
        className="flex min-h-11 items-center gap-2 rounded-full border-[1.5px] border-hong-phan py-0.5 pl-0.5 pr-0.5 text-hong-sen xl:pr-3 transition-colors duration-200 hover:bg-hong-nhat"
      >
        <AccountAvatar user={user} />
        <span className="hidden max-w-[14ch] truncate text-sm font-bold xl:inline">{displayName(user)}</span>
        <ChevronDown size={16} aria-hidden="true" />
      </button>
      {open && (
        <div
          id={menuId}
          className="dropdown-in absolute right-0 z-50 mt-2 w-64 overflow-hidden rounded-xl border border-hong-phan/60 bg-white py-1 shadow-[0_18px_40px_-18px_rgba(184,58,114,0.4)]"
        >
          <div className="border-b border-hong-phan/50 px-4 py-3">
            <p className="m-0 truncate text-sm font-bold text-muc">{displayName(user)}</p>
            <p className="m-0 truncate text-sm text-chu-phu">{user.email}</p>
          </div>
          <button type="button" className={itemClass} onClick={choose(onOpenProfile)}>
            <UserIcon size={18} aria-hidden="true" className="text-hong-sen" />
            {labels.myProfile}
          </button>
          {user.isRegistered && (
            <button type="button" className={itemClass} onClick={choose(onScanDoll)}>
              <QrCode size={18} aria-hidden="true" className="text-hong-sen" />
              {labels.scanDoll}
            </button>
          )}
          <div className="mx-4 my-1 h-px bg-hong-phan/50" />
          <button type="button" className={`${itemBase} text-do-son`} onClick={choose(onLogout)}>
            <LogOut size={18} aria-hidden="true" />
            {labels.logout}
          </button>
        </div>
      )}
    </div>
  );
}

export default AccountMenu;
