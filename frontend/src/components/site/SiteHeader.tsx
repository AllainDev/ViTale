'use client';

import { useCallback, useEffect, useId, useRef, useState, type CSSProperties } from 'react';
import Link from 'next/link';
import { isHidden, pathFor } from '../../lib/routes';
import { Lock, LogOut, Menu, QrCode, User as UserIcon, X } from 'lucide-react';
import type { ActiveScreen } from '../../types';
import type { User } from '../../context/AuthContext';
import type { Translations } from '../../lib/i18n';
import { Button } from '../ui/Button';
import { AccountAvatar, AccountMenu, displayName } from './AccountMenu';
import { LanguageSwitch, type SiteLanguage } from './LanguageSwitch';
import { ThemeToggle } from './ThemeToggle';
import { useNavOverflow } from '../../hooks/useNavOverflow';

/**
 * SiteHeader — TASK-R02 bước 5, chỉnh theo phản hồi 2026-09-27 (D8):
 * nền TRẮNG, gọn như bản cũ (64–72px, thu về 56–64px khi cuộn, đổ bóng hồng nhẹ),
 * logo chữ in hoa giãn cách, menu chữ in hoa nhỏ với gạch chân chạy từ giữa ra,
 * công tắc EN/VI dạng viên thuốc, nút Đăng nhập nền hồng cánh sen.
 * Dưới 1024px: nút hamburger mở tấm phủ trắng, mục menu trượt vào lần lượt.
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
  /** Trang chủ: header trong suốt nằm trên tranh hero, mờ đục dần khi cuộn. */
  overlay?: boolean;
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
  overlay = false,
}: SiteHeaderProps) {
  const s = t.site;
  const [menuOpen, setMenuOpen] = useState(false);
  const burgerRef = useRef<HTMLButtonElement>(null);
  const closeRef = useRef<HTMLButtonElement>(null);
  const panelId = useId();
  const registered = !!user?.isRegistered;
  const [scrolled, setScrolled] = useState(false);
  // Trang chủ: header trong suốt suốt phần hành trình (cảnh 01–08), chỉ hiện nền khi tới bản đồ (phần 09)
  const [overStage, setOverStage] = useState(overlay);

  // Header thu nhỏ + đổ bóng khi trang đã cuộn.
  useEffect(() => {
    const onScroll = () => {
      setScrolled(window.scrollY > 8);
      if (overlay) {
        const map = document.getElementById('jn-map');
        setOverStage(map ? map.getBoundingClientRect().top > 90 : window.scrollY <= 8);
      }
    };
    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });
    window.addEventListener('resize', onScroll);
    return () => {
      window.removeEventListener('scroll', onScroll);
      window.removeEventListener('resize', onScroll);
    };
  }, [overlay]);
  const transparent = overlay && overStage;

  // V3-07: Nàng Tấm (Trợ lý 3D, mở cho mọi người — E1) · Khám phá · Hành trình · Búp bê · Hộ chiếu số · Premium · Liên hệ.
  // Premium (20/10, mở bán): luôn có trong menu — không phải chờ hết lượt chat mới thấy chỗ nâng cấp.
  const items = ([
    { id: 'assistant', label: s.nav.guide, locked: false },
    { id: 'home', label: s.nav.home, locked: false },
    { id: 'journey', label: s.nav.journey, locked: false },
    { id: 'collections', label: s.nav.dolls, locked: false },
    { id: 'passport', label: s.nav.passport, locked: !registered },
    { id: 'premium', label: s.nav.premium, locked: false },
    { id: 'contact', label: s.nav.contact, locked: false },
  ] as NavItem[]).filter((item) => !isHidden(item.id));

  // Thu gọn theo độ dài chữ thật; null (chưa đo) ⇒ dự phòng CSS `lg`.
  const navBoxRef = useRef<HTMLDivElement>(null);
  const collapsed = useNavOverflow(navBoxRef, [language, registered, user?.fullName]);
  const navVis = collapsed === null ? 'invisible lg:visible' : collapsed ? 'invisible' : '';
  const burgerVis = collapsed === null ? 'flex lg:hidden' : collapsed ? 'flex' : 'hidden';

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

  // Nav đã vừa lại (màn rộng ra) thì đóng tấm phủ.
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- đóng tấm phủ khi kết quả đo nav đổi
    if (collapsed === false) setMenuOpen(false);
  }, [collapsed]);

  // V3-06: điều hướng bằng <Link> (URL thật, prefetch, mở tab mới được); onNavigate giữ cho nơi khác gọi.
  void onNavigate;
  const href = (screen: ActiveScreen) => pathFor(language, screen);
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
    <Link
      href={href(isHidden('home') ? 'assistant' : 'home')}
      onClick={() => setMenuOpen(false)}
      aria-label={s.homeLabel}
      className="flex min-h-11 items-center whitespace-nowrap font-heading text-[22px] font-bold uppercase leading-none tracking-[0.22em] text-muc transition-colors duration-300 hover:text-hong-sen lg:text-[26px]"
    >
      {t.brandName}
    </Link>
  );

  return (
    <header
      data-scrolled={scrolled && !transparent ? 'true' : 'false'}
      data-transparent={transparent ? 'true' : 'false'}
      className={`site-header sticky top-0 z-30 border-b pt-[env(safe-area-inset-top)] ${
        transparent
          ? 'border-transparent bg-transparent'
          : overlay
            ? 'border-muc/10 bg-kem/85 backdrop-blur-md'
            : 'border-hong-phan/40 bg-white'
      }`}
    >
      {/* V3-07: chiều cao cố định 56/64px; lưới auto|1fr|auto — nav giữa co theo chỗ trống, không đẩy 2 bên. */}
      <div className="site-header-row mx-auto grid h-14 max-w-[1440px] grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-4 px-5 lg:h-16 lg:px-10">
        {logo}

        {/* Desktop — luôn dựng để đo; không vừa thì ẩn (invisible) và dùng nút menu. */}
        <div ref={navBoxRef} className="flex min-w-0 justify-center overflow-hidden">
        <nav aria-label={s.mainNav} aria-hidden={collapsed ? true : undefined} className={navVis}>
          <ul className="m-0 flex list-none items-center gap-6 whitespace-nowrap p-0 xl:gap-7">
            {items.map((item) => {
              const active = activeScreen === item.id;
              return (
                <li key={item.id}>
                  <Link
                    href={href(item.id)}
                    tabIndex={collapsed ? -1 : undefined}
                    aria-current={active ? 'page' : undefined}
                    className={`nav-link flex min-h-11 items-center gap-1.5 whitespace-nowrap text-[clamp(12px,0.7rem+0.25vw,14px)] font-extrabold uppercase tracking-[0.08em] transition-colors duration-300 ${
                      active ? 'text-hong-sen' : 'text-muc hover:text-hong-sen'
                    }`}
                  >
                    {item.label}
                    {item.locked && (
                      <>
                        <Lock size={12} aria-hidden="true" className="text-chu-phu/70" />
                        <span className="sr-only">({s.signInRequired})</span>
                      </>
                    )}
                  </Link>
                </li>
              );
            })}
          </ul>
        </nav>
        </div>

        <div className="flex items-center justify-end gap-3">
        <ThemeToggle lightLabel={t.chat.lightMode} darkLabel={t.chat.darkMode} />
        <div className="hidden items-center gap-4 md:flex">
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
            <Button onClick={onSignIn} className="min-h-10 whitespace-nowrap px-6 text-[13px] uppercase tracking-[0.08em]">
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
          className={`h-11 w-11 shrink-0 items-center justify-center rounded-full text-muc transition-colors duration-200 hover:bg-hong-nhat hover:text-hong-sen ${burgerVis}`}
        >
          <Menu size={26} aria-hidden="true" />
        </button>
        </div>
      </div>

      {menuOpen && (
        <div
          id={panelId}
          role="dialog"
          aria-modal="true"
          aria-label={s.menu}
          className="overlay-in fixed inset-0 z-50 flex flex-col overflow-y-auto bg-white"
        >
          <div className="flex h-16 shrink-0 items-center justify-between border-b border-hong-phan/50 px-5">
            {logo}
            <button
              ref={closeRef}
              type="button"
              onClick={closeMenu}
              aria-label={s.closeMenu}
              className="flex h-11 w-11 items-center justify-center rounded-full text-muc transition-colors duration-200 hover:bg-hong-nhat hover:text-hong-sen"
            >
              <X size={26} aria-hidden="true" />
            </button>
          </div>

          <nav aria-label={s.mainNav} className="px-5 pt-6">
            <ul className="m-0 flex list-none flex-col p-0">
              {items.map((item, i) => {
                const active = activeScreen === item.id;
                return (
                  <li
                    key={item.id}
                    className="item-in border-b border-hong-phan/50"
                    style={{ '--item-delay': `${80 + i * 60}ms` } as CSSProperties}
                  >
                    <Link
                      href={href(item.id)}
                      onClick={() => setMenuOpen(false)}
                      aria-current={active ? 'page' : undefined}
                      className={`flex min-h-14 w-full items-center gap-2 text-left font-heading text-[28px] font-semibold ${
                        active ? 'text-hong-sen' : 'text-muc'
                      }`}
                    >
                      {item.label}
                      {item.locked && (
                        <>
                          <Lock size={16} aria-hidden="true" className="text-chu-phu/70" />
                          <span className="sr-only">({s.signInRequired})</span>
                        </>
                      )}
                    </Link>
                  </li>
                );
              })}
            </ul>
          </nav>

          <div className="item-in mt-auto flex flex-col gap-4 px-5 pb-8 pt-8" style={{ '--item-delay': '420ms' } as CSSProperties}>
            <div className="flex items-center justify-between">
              <span className="text-sm font-bold text-chu-phu">{s.language}</span>
              {langSwitch}
            </div>
            {registered && user ? (
              <div className="flex flex-col gap-1 rounded-xl border border-hong-phan/60 p-2">
                <div className="flex items-center gap-3 px-2 py-2">
                  <AccountAvatar user={user} size={36} />
                  <div className="min-w-0">
                    <p className="m-0 truncate text-base font-bold text-muc">{displayName(user)}</p>
                    <p className="m-0 truncate text-sm text-chu-phu">{user.email}</p>
                  </div>
                </div>
                <button type="button" onClick={act(onOpenProfile)} className="flex min-h-11 items-center gap-3 px-2 text-left text-muc">
                  <UserIcon size={18} aria-hidden="true" className="text-hong-sen" />
                  {s.myProfile}
                </button>
                <button type="button" onClick={act(onScanDoll)} className="flex min-h-11 items-center gap-3 px-2 text-left text-muc">
                  <QrCode size={18} aria-hidden="true" className="text-hong-sen" />
                  {s.scanDoll}
                </button>
                <button type="button" onClick={act(onLogout)} className="flex min-h-11 items-center gap-3 px-2 text-left text-do-son">
                  <LogOut size={18} aria-hidden="true" />
                  {s.logout}
                </button>
              </div>
            ) : (
              <Button fullWidth onClick={act(onSignIn)} className="uppercase tracking-[0.12em]">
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
