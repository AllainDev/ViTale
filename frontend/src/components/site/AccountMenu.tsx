'use client';

import { useEffect, useId, useRef, useState } from 'react';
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

export function AccountAvatar({ user, size = 28 }: { user: User; size?: number }) {
  if (user.avatar) {
    return (
      // eslint-disable-next-line @next/next/no-img-element -- ảnh đại diện Google/Facebook, host không cố định, không cần tối ưu
      <img src={user.avatar} alt="" width={size} height={size} className="shrink-0 rounded-full object-cover" style={{ width: size, height: size }} />
    );
  }
  return (
    <span
      aria-hidden="true"
      className="flex shrink-0 items-center justify-center rounded-full bg-vang-dat-dam font-heading text-sm font-semibold text-giay-do"
      style={{ width: size, height: size }}
    >
      {user.email[0]?.toUpperCase()}
    </span>
  );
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

  const itemBase = 'flex min-h-11 w-full items-center gap-3 px-4 text-left text-base hover:bg-giay-do-dam/60';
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
        className="flex min-h-11 items-center gap-2 rounded-full border-[1.5px] border-vang-dat-dam py-1 pl-1 pr-3 text-vang-dat-dam hover:bg-vang-dat-dam/5"
      >
        <AccountAvatar user={user} />
        <span className="max-w-[9rem] truncate text-sm font-bold">{displayName(user)}</span>
        <ChevronDown size={16} aria-hidden="true" />
      </button>
      {open && (
        <div
          id={menuId}
          className="absolute right-0 z-50 mt-2 w-64 overflow-hidden rounded-[6px] border border-vang-dat/30 bg-giay-do py-1 shadow-lg shadow-muc/10"
        >
          <div className="border-b border-vang-dat/20 px-4 py-3">
            <p className="m-0 truncate text-sm font-bold text-muc">{displayName(user)}</p>
            <p className="m-0 truncate text-sm text-nau-canh-gian">{user.email}</p>
          </div>
          <button type="button" className={itemClass} onClick={choose(onOpenProfile)}>
            <UserIcon size={18} aria-hidden="true" className="text-vang-dat-dam" />
            {labels.myProfile}
          </button>
          {user.isRegistered && (
            <button type="button" className={itemClass} onClick={choose(onScanDoll)}>
              <QrCode size={18} aria-hidden="true" className="text-vang-dat-dam" />
              {labels.scanDoll}
            </button>
          )}
          <div className="mx-4 my-1 h-px bg-vang-dat/20" />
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
