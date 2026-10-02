'use client';

import { HeritageStamp } from '../ui/HeritageStamp';
import type { OwnedDoll } from '../../lib/api';

/**
 * V11: hiệu ứng "đã mở khoá" — ảnh bìa tròn 160 px, con dấu "đóng" xuống
 * (HeritageStamp animate: scale 1.15 → 1, 200 ms; tự tắt khi prefers-reduced-motion).
 */
export default function UnlockCelebration({ doll, language, caption }: {
  doll: OwnedDoll;
  language: 'en' | 'vi';
  caption: string;
}) {
  const name = language === 'vi' ? (doll.nameVi ?? doll.nameEn) : doll.nameEn;
  return (
    <div className="flex flex-col items-center gap-4" aria-live="polite">
      <div className="relative h-40 w-40">
        <div className="h-40 w-40 overflow-hidden rounded-full border-4 border-white shadow-lg bg-hong-phan/40">
          {doll.coverImageUrl && (
            // eslint-disable-next-line @next/next/no-img-element -- ảnh R2/ngoài, kích thước cố định
            <img src={doll.coverImageUrl} alt="" className="h-full w-full object-cover" />
          )}
        </div>
        <div className="absolute -bottom-3 -right-3">
          <HeritageStamp label={name} size={72} animate ariaLabel={name} />
        </div>
      </div>
      <h1 className="font-heading text-2xl text-muc">{name}</h1>
      <p className="text-sm text-chu-phu">{caption}</p>
    </div>
  );
}
