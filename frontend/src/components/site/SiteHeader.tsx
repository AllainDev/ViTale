'use client';

import { useCallback, useEffect, useId, useRef, useState } from 'react';
import { Lock, LogOut, Menu, QrCode, User as UserIcon, X } from 'lucide-react';
import type { ActiveScreen } from '../../types';
import type { User } from '../../context/AuthContext';
import type { Translations } from '../../lib/i18n';
import { Button } from '../ui/Button';
import { AccountAvatar, AccountMenu, displayName } from './AccountMenu';
import { LanguageSwitch, type SiteLanguage } from './LanguageSwitch';

/**
 * SiteHeader — TASK-R02 bước 5.
 * Nền giấy dó đặc, logo chữ "ViTale" (font tiêu đề, vàng đất đậm), menu
 * Dolls · AI Passport · 3D Guide · Contact (giữ các màn hình ?screen= cũ),
 * nút EN/VI, nút Đăng nhập dạng secondary. Dưới 1024px: nút hamburger mở
 * tấm phủ toàn màn hình nền giấy dó.
 */
export interface SiteHeaderProps {
  activeScreen: ActiveScreen;
  onNavigate: (screen: ActiveScreen) => void;
  language: SiteLanguage;
  onLanguageChange: (lang: SiteLanguage) => void;
  user: User | null;
  onSignIn: () => void;
  onOpenProfile: () => void;
  onScanDoll: () => void;
  onLogout: () => void;
  t: Translations;
}

type NavItem = { id: ActiveScreen; label: string; locked: boolean };

export function SiteHeader({
  activeScreen,
  onNavigate,
  language,
  onLanguageChange,
  user,
  onSignIn,
  onOpenProfile,
  onScanDoll,
  onLogout,
  t,
}: SiteHeaderProps) {
  const s = t.site;
  const [menuOpen, setMenuOpen] = useState(false);
  const burgerRef = useRef<HTMLButtonElement>(null);
  const closeRef = useRef<HTMLButtonElement>(null);
  const panelId = useId();
  const registered = !!user?.isRegistered;

  const items: NavItem[] = [
    { id: 'home', label: s.nav.home, locked: false },
    { id: 'collections', label: s.nav.dolls, locked: false },
    { id: 'passport', label: s.nav.passport, locked: !registered },
    { id: 'assistant', label: s.nav.guide, locked: !registered },
    { id: 'contact', label: s.nav.contact, locked: false },
  ];

  const closeMenu = useCallback(() => {
    setMenuOpen(false);
    burgerRef.current?.focus();
  }, []);

  // Tấm phủ mobile: khoá cuộn trang, Esc để đóng, đưa focus vào nút đóng.
  useEffect(() => {
    if (!menuOpen) return;
    const prevOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    closeRef.current?.focus();
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') closeMenu();
    };
    document.addEventListener('keydown', onKey);
    return () => {
      document.body.style.overflow = prevOverflow;
      document.removeEventListener('keydown', onKey);
    };
  }, [menuOpen, closeMenu]);

  // Lên màn hình lớn thì đóng tấm phủ.
  useEffect(() => {
    if (!menuOpen) return;
    const mq = window.matchMedia('(min-width: 1024px)');
    const onChange = () => { if (mq.matches) setMenuOpen(false); };
    mq.addEventListener('change', onChange);
    return () => mq.removeEventListener('change', onChange);
  }, [menuOpen]);

  const go = (screen: ActiveScreen) => {
    setMenuOpen(false);
    onNavigate(screen);
  };
  const act = (fn: () => void) => () => {
    setMenuOpen(false);
    fn();
  };

  const langSwitch = (
    <LanguageSwitch
      language={language}
      onChange={onLanguageChange}
      groupLabel={s.language}
      labels={{ en: s.switchToEn, vi: s.switchToVi }}
    />
  );

  const logo = (
    <button
      type="button"
      onClick={() => go('home')}
      aria-label={s.homeLabel}
      className="flex min-h-11 items-center font-heading text-[28px] font-semibold leading-none text-vang-dat-dam lg:text-[34px]"
    >
      {t.brandName}
    </button>
  );

  return (
    <header className="sticky top-0 z-30 border-b border-vang-dat/20 bg-giay-do">
      <div className="mx-auto flex h-16 max-w-[1200px] items-center justify-between gap-4 px-5 lg:h-[88px] lg:px-10">
        {logo}

        {/* Desktop */}
        <nav aria-label={s.mainNav} className="hidden lg:block">
          <ul className="m-0 flex list-none items-center gap-7 p-0">
            {items.map((item) => {
              const active = activeScreen === item.id;
              return (
                <li key={item.id}>
                  <button
                    type="button"
                    onClick={() => go(item.id)}
                    aria-current={active ? 'page' : undefined}
                    className={`flex min-h-11 items-center gap-1.5 text-base font-semibold underline-offset-8 decoration-2 decoration-vang-dat hover:underline ${
                      active ? 'text-vang-dat-dam underline' : 'text-muc'
                    }`}
                  >
                    {item.label}
                    {item.locked && (
                      <>
                        <Lock size={13} aria-hidden="true" className="text-vang-dat" />
                        <span className="sr-only">({s.signInRequired})</span>
                      </>
                    )}
                  </button>
                </li>
              );
            })}
          </ul>
        </nav>

        <div className="hidden items-center gap-4 lg:flex">
          {langSwitch}
          {registered && user ? (
            <AccountMenu
              user={user}
              labels={{ accountMenu: s.accountMenu, myProfile: s.myProfile, scanDoll: s.scanDoll, logout: s.logout }}
              onOpenProfile={onOpenProfile}
              onScanDoll={onScanDoll}
              onLogout={onLogout}
            />
          ) : (
            <Button variant="secondary" onClick={onSignIn}>
              {s.signIn}
            </Button>
          )}
        </div>

        {/* Mobile */}
        <button
          ref={burgerRef}
          type="button"
          onClick={() => setMenuOpen(true)}
          aria-expanded={menuOpen}
          aria-controls={panelId}
          aria-label={s.openMenu}
          className="flex h-11 w-11 items-center justify-center rounded-full text-vang-dat-dam lg:hidden"
        >
          <Menu size={26} aria-hidden="true" />
        </button>
      </div>

      {menuOpen && (
        <div
          id={panelId}
          role="dialog"
          aria-modal="true"
          aria-label={s.menu}
          className="fixed inset-0 z-50 flex flex-col overflow-y-auto bg-giay-do lg:hidden"
        >
          <div className="flex h-16 shrink-0 items-center justify-between border-b border-vang-dat/20 px-5">
            {logo}
            <button
              ref={closeRef}
              type="button"
              onClick={closeMenu}
              aria-label={s.closeMenu}
              className="flex h-11 w-11 items-center justify-center rounded-full text-vang-dat-dam"
            >
              <X size={26} aria-hidden="true" />
            </button>
          </div>

          <nav aria-label={s.mainNav} className="px-5 pt-6">
            <ul className="m-0 flex list-none flex-col p-0">
              {items.map((item) => {
                const active = activeScreen === item.id;
                return (
                  <li key={item.id} className="border-b border-vang-dat/20">
                    <button
                      type="button"
                      onClick={() => go(item.id)}
                      aria-current={active ? 'page' : undefined}
                      className={`flex min-h-14 w-full items-center gap-2 text-left font-heading text-[28px] font-semibold ${
                        active ? 'text-vang-dat-dam underline decoration-2 decoration-vang-dat underline-offset-8' : 'text-muc'
                      }`}
                    >
                      {item.label}
                      {item.locked && (
                        <>
                          <Lock size={16} aria-hidden="true" className="text-vang-dat" />
                          <span className="sr-only">({s.signInRequired})</span>
                        </>
                      )}
                    </button>
                  </li>
                );
              })}
            </ul>
          </nav>

          <div className="mt-auto flex flex-col gap-4 px-5 pb-8 pt-8">
            <div className="flex items-center justify-between">
              <span className="text-sm font-bold text-nau-canh-gian">{s.language}</span>
              {langSwitch}
            </div>
            {registered && user ? (
              <div className="flex flex-col gap-1 rounded-[6px] border border-vang-dat/30 p-2">
                <div className="flex items-center gap-3 px-2 py-2">
                  <AccountAvatar user={user} size={36} />
                  <div className="min-w-0">
                    <p className="m-0 truncate text-base font-bold text-muc">{displayName(user)}</p>
                    <p className="m-0 truncate text-sm text-nau-canh-gian">{user.email}</p>
                  </div>
                </div>
                <button type="button" onClick={act(onOpenProfile)} className="flex min-h-11 items-center gap-3 px-2 text-left text-muc">
                  <UserIcon size={18} aria-hidden="true" className="text-vang-dat-dam" />
                  {s.myProfile}
                </button>
                <button type="button" onClick={act(onScanDoll)} className="flex min-h-11 items-center gap-3 px-2 text-left text-muc">
                  <QrCode size={18} aria-hidden="true" className="text-vang-dat-dam" />
                  {s.scanDoll}
                </button>
                <button type="button" onClick={act(onLogout)} className="flex min-h-11 items-center gap-3 px-2 text-left text-do-son">
                  <LogOut size={18} aria-hidden="true" />
                  {s.logout}
                </button>
              </div>
            ) : (
              <Button variant="secondary" fullWidth onClick={act(onSignIn)}>
                {s.signIn}
              </Button>
            )}
          </div>
        </div>
      )}
    </header>
  );
}

export default SiteHeader;
