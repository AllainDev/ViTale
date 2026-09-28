'use client';

import type { CSSProperties } from 'react';
import type { Translations } from '../../lib/i18n';
import { BrocadeBand } from '../ui/BrocadeBand';
import { DongSonDrum } from '../ui/DongSonDrum';

/**
 * SiteFooter — TASK-R02 bước 6, đổi màu theo bảng "Búp bê Quan họ" (D8).
 * Nền hồng nhạt, chữ mực, điểm nhấn hồng cánh sen; dải thổ cẩm hồng–vàng ở mép trên,
 * trống đồng mờ ở góc. Các cột hiện dần khi cuộn tới.
 */
export interface SiteFooterProps {
  t: Translations;
  onContact: () => void;
  /** Về chúng tôi / Chính sách / Điều khoản chưa có trang riêng — giữ hành vi cũ (thông báo). */
  onInfo: (message: string) => void;
}

const delay = (ms: number) => ({ '--reveal-delay': `${ms}ms` }) as CSSProperties;

export function SiteFooter({ t, onContact, onInfo }: SiteFooterProps) {
  const f = t.site.footer;
  const year = new Date().getFullYear();
  const linkClass =
    'nav-link flex min-h-11 items-center text-left text-[15px] text-muc transition-colors duration-200 hover:text-hong-sen';

  return (
    <footer className="relative overflow-hidden bg-hong-nhat text-muc">
      <BrocadeBand palette="brand" cell={2} />
      <div className="pointer-events-none absolute -bottom-32 -right-24" aria-hidden="true">
        <DongSonDrum size={420} opacity={0.08} className="text-hong-sen" />
      </div>

      <div className="relative mx-auto grid max-w-[1200px] grid-cols-1 gap-10 px-5 py-14 md:grid-cols-3 md:gap-16 lg:px-10 lg:py-[72px]">
        <div data-reveal="" className="flex flex-col gap-2.5">
          <p className="m-0 font-heading text-[26px] font-semibold uppercase leading-none tracking-[0.2em]">{t.brandName}</p>
          <p className="script-vi m-0 text-[26px] text-hong-sen">
            {f.scriptLine}
          </p>
          <p className="m-0 max-w-[30ch] text-[15px] leading-relaxed text-chu-phu">{f.mission}</p>
        </div>

        <nav data-reveal="" style={delay(120)} aria-label={f.linksLabel}>
          <ul className="m-0 flex list-none flex-col items-start gap-1 p-0">
            <li><button type="button" className={linkClass} onClick={() => onInfo(f.about)}>{f.about}</button></li>
            <li><button type="button" className={linkClass} onClick={() => onInfo(f.privacy)}>{f.privacy}</button></li>
            <li><button type="button" className={linkClass} onClick={() => onInfo(f.terms)}>{f.terms}</button></li>
            <li><button type="button" className={linkClass} onClick={onContact}>{f.contact}</button></li>
          </ul>
        </nav>

        <address data-reveal="" style={delay(240)} className="flex flex-col gap-1.5 text-[15px] not-italic leading-relaxed">
          {/* Địa chỉ / giờ mở cửa chưa xác nhận ⇒ chuỗi rỗng ⇒ ẩn (kể cả tiêu đề). */}
          {(f.address || f.hours) && (
            <p className="m-0 text-xs font-extrabold uppercase tracking-[0.14em] text-hong-sen">{f.findUs}</p>
          )}
          {f.address && <p className="m-0">{f.address}</p>}
          {f.hours && <p className="m-0">{f.hours}</p>}
          <p className="m-0 pt-3 text-chu-phu">
            © <span suppressHydrationWarning>{year}</span> ViTale
          </p>
        </address>
      </div>
    </footer>
  );
}

export default SiteFooter;
