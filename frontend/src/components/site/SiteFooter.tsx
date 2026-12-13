'use client';

import type { CSSProperties } from 'react';
import Link from 'next/link';
import { Mail, Phone } from 'lucide-react';
import { isHidden } from '../../lib/routes';
import type { Translations } from '../../lib/i18n';
import type { ActiveScreen } from '../../types';
import { CONTACT_EMAIL, CONTACT_PHONE, CONTACT_PHONE_TEL, SOCIAL_LINKS } from '../../lib/contactInfo';
import { FacebookIcon, TikTokIcon } from '../ui/SocialIcons';
import { BrocadeBand } from '../ui/BrocadeBand';
import { DongSonDrum } from '../ui/DongSonDrum';

/**
 * SiteFooter — nền hồng nhạt, dải thổ cẩm ở mép trên, trống đồng mờ ở góc.
 * 4 cột: thương hiệu · khám phá (đổi screen) · pháp lý (trang riêng) · liên hệ; dải bản quyền ở đáy.
 */
export interface SiteFooterProps {
  t: Translations;
  onNavigate: (screen: ActiveScreen) => void;
}

const delay = (ms: number) => ({ '--reveal-delay': `${ms}ms` }) as CSSProperties;

export function SiteFooter({ t, onNavigate }: SiteFooterProps) {
  const f = t.site.footer;
  const nav = t.site.nav;
  const year = new Date().getFullYear();
  const linkClass =
    'nav-link flex min-h-11 items-center gap-2 text-left text-[15px] text-muc transition-colors duration-200 hover:text-hong-sen';
  const headClass = 'm-0 mb-2 text-xs font-extrabold uppercase tracking-[0.14em] text-hong-sen';

  return (
    <footer className="relative overflow-hidden bg-hong-nhat text-muc">
      <BrocadeBand palette="brand" cell={2} />
      <div className="pointer-events-none absolute -bottom-32 -right-24" aria-hidden="true">
        <DongSonDrum size={420} opacity={0.08} className="text-hong-sen" />
      </div>

      <div className="relative mx-auto grid max-w-[1200px] grid-cols-1 gap-10 px-5 py-14 sm:grid-cols-2 lg:grid-cols-[1.4fr_1fr_1fr_1.2fr] lg:gap-12 lg:px-10 lg:py-[72px]">
        <div data-reveal="" className="flex flex-col gap-2.5">
          <p className="m-0 font-heading text-[26px] font-semibold uppercase leading-none tracking-[0.2em]">{t.brandName}</p>
          <p className="script-vi m-0 text-[26px] text-hong-sen">{f.scriptLine}</p>
          <p className="m-0 max-w-[30ch] text-[15px] leading-relaxed text-chu-phu">{f.mission}</p>
        </div>

        <nav data-reveal="" style={delay(120)} aria-label={f.linksLabel}>
          <p className={headClass}>{f.linksLabel}</p>
          <ul className="m-0 flex list-none flex-col items-start p-0">
            {!isHidden('home') && <li><button type="button" className={linkClass} onClick={() => onNavigate('home')}>{nav.home}</button></li>}
            <li><button type="button" className={linkClass} onClick={() => onNavigate('collections')}>{nav.dolls}</button></li>
            <li><button type="button" className={linkClass} onClick={() => onNavigate('premium')}>{nav.premium}</button></li>
            <li><button type="button" className={linkClass} onClick={() => onNavigate('contact')}>{nav.contact}</button></li>
          </ul>
        </nav>

        <nav data-reveal="" style={delay(200)} aria-label={f.legalLabel}>
          <p className={headClass}>{f.legalLabel}</p>
          <ul className="m-0 flex list-none flex-col items-start p-0">
            <li><Link href="/privacy" className={linkClass}>{f.privacy}</Link></li>
            <li><Link href="/terms" className={linkClass}>{f.terms}</Link></li>
            <li><Link href="/data-deletion" className={linkClass}>{f.dataDeletion}</Link></li>
          </ul>
        </nav>

        <address data-reveal="" style={delay(280)} className="flex flex-col text-[15px] not-italic leading-relaxed">
          <p className={headClass}>{f.contactLabel}</p>
          <a href={`mailto:${CONTACT_EMAIL}`} className={linkClass}><Mail size={16} className="shrink-0 text-hong-sen" aria-hidden="true" />{CONTACT_EMAIL}</a>
          <a href={CONTACT_PHONE_TEL} className={linkClass}><Phone size={16} className="shrink-0 text-hong-sen" aria-hidden="true" />{CONTACT_PHONE}</a>
          {/* Địa chỉ / giờ mở cửa chưa xác nhận ⇒ chuỗi rỗng ⇒ ẩn. */}
          {f.address && <p className="m-0 mt-2">{f.address}</p>}
          {f.hours && <p className="m-0">{f.hours}</p>}
          {SOCIAL_LINKS.length > 0 && (
            <ul className="m-0 mt-2 flex list-none gap-2 p-0" aria-label={t.contactPage.followUs}>
              {SOCIAL_LINKS.map((l) => (
                <li key={l.key}>
                  <a href={l.href} target="_blank" rel="noopener noreferrer"
                    aria-label={l.key === 'facebook' ? t.contactPage.onFacebook : t.contactPage.onTiktok}
                    className="grid h-11 w-11 place-items-center rounded-full border border-muc/15 text-muc transition-colors hover:border-hong-sen hover:text-hong-sen focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
                    {l.key === 'facebook' ? <FacebookIcon /> : <TikTokIcon />}
                  </a>
                </li>
              ))}
            </ul>
          )}
        </address>
      </div>

      <div className="relative border-t border-muc/10">
        <div className="mx-auto flex max-w-[1200px] flex-col gap-1 px-5 py-5 text-[13px] text-chu-phu sm:flex-row sm:justify-between lg:px-10">
          <p className="m-0">© <span suppressHydrationWarning>{year}</span> ViTale. {f.rights}</p>
          <p className="m-0">{f.madeIn}</p>
        </div>
      </div>
    </footer>
  );
}

export default SiteFooter;
