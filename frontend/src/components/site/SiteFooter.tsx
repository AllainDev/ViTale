'use client';

import type { Translations } from '../../lib/i18n';
import { BrocadeBand } from '../ui/BrocadeBand';
import { DongSonDrum } from '../ui/DongSonDrum';

/**
 * SiteFooter — TASK-R02 bước 6.
 * Nền nâu đất, chữ giấy dó, điểm vàng đất; dải thổ cẩm ở mép trên, trống đồng mờ ở góc.
 * Logo, 1 câu sứ mệnh, liên kết, địa chỉ [CẦN XÁC NHẬN], năm bản quyền tự động.
 */
export interface SiteFooterProps {
  t: Translations;
  onContact: () => void;
  /** Về chúng tôi / Chính sách / Điều khoản chưa có trang riêng — giữ hành vi cũ (thông báo). */
  onInfo: (message: string) => void;
}

export function SiteFooter({ t, onContact, onInfo }: SiteFooterProps) {
  const f = t.site.footer;
  const year = new Date().getFullYear();
  const linkClass =
    'flex min-h-11 items-center text-left text-[15px] text-giay-do underline-offset-4 hover:underline focus-visible:outline-giay-do';

  return (
    <footer className="relative overflow-hidden bg-nau-dat text-giay-do">
      <BrocadeBand palette="brand" cell={2} />
      <div className="pointer-events-none absolute -bottom-32 -right-24" aria-hidden="true">
        <DongSonDrum size={420} opacity={0.09} className="text-giay-do" />
      </div>

      <div className="relative mx-auto grid max-w-[1200px] grid-cols-1 gap-10 px-5 py-14 md:grid-cols-3 md:gap-16 lg:px-10 lg:py-[72px]">
        <div className="flex flex-col gap-2.5">
          <p className="m-0 font-heading text-[34px] font-semibold leading-none">{t.brandName}</p>
          <p lang="vi" className="script-vi m-0 text-[26px] text-vang-dat">
            {f.scriptLine}
          </p>
          <p className="m-0 max-w-[30ch] text-[15px] leading-relaxed">{f.mission}</p>
        </div>

        <nav aria-label={f.linksLabel}>
          <ul className="m-0 flex list-none flex-col gap-1 p-0">
            <li><button type="button" className={linkClass} onClick={() => onInfo(f.about)}>{f.about}</button></li>
            <li><button type="button" className={linkClass} onClick={() => onInfo(f.privacy)}>{f.privacy}</button></li>
            <li><button type="button" className={linkClass} onClick={() => onInfo(f.terms)}>{f.terms}</button></li>
            <li><button type="button" className={linkClass} onClick={onContact}>{f.contact}</button></li>
          </ul>
        </nav>

        <address className="flex flex-col gap-1.5 text-[15px] not-italic leading-relaxed">
          <p className="m-0 font-bold">{f.findUs}</p>
          <p className="m-0">{f.address}</p>
          <p className="m-0">{f.hours}</p>
          <p className="m-0 pt-3 opacity-80">
            © <span suppressHydrationWarning>{year}</span> ViTale
          </p>
        </address>
      </div>
    </footer>
  );
}

export default SiteFooter;
