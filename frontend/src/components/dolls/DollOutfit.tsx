'use client';

import { format, type Language, type Translations } from '../../lib/i18n';
import { pickLang } from './types';
import type { DollDetail } from './types';

type Props = {
  doll: DollDetail;
  t: Translations;
  language: Language;
};

/**
 * P06 — Khối "What she wears" (DOLLS-BRIEF mục 5).
 * - Ảnh minh hoạ: nếu slug = nang-tam → dùng `nang-tam-character-sheet.webp` (ảnh có sẵn trong public).
 *   Ngược lại: ảnh gallery thứ 4 (index 3) hoặc ảnh đầu nếu thiếu.
 * - Danh sách `outfit` chấm màu hong-sen / vang-non / xanh-ngoc luân phiên,
 *   tên in đậm (VI), note EN (1 câu giải thích nếu có).
 */
export default function DollOutfit({ doll, t, language }: Props) {
  // Outfit phù hợp với ngôn ngữ đang xem; nếu rỗng thì ẩn section.
  const items = language === 'vi' ? doll.outfitVi : doll.outfitEn;
  if (items.length === 0) return null;

  // Ảnh minh hoạ theo slug
  let demoImage: string;
  if (doll.slug === 'nang-tam') {
    demoImage = '/images/dolls/nang-tam/nang-tam-character-sheet.webp';
  } else {
    demoImage = doll.images[3]?.url ?? doll.images[0]?.url ?? '';
  }
  if (!demoImage) return null;

  const colors = ['bg-hong-sen', 'bg-vang-non', 'bg-xanh-ngoc'] as const;

  return (
    <section
      data-reveal=""
      aria-labelledby="doll-outfit-title"
      className="bg-white border border-hong-phan/40 rounded-2xl p-6 md:p-8 grid grid-cols-1 md:grid-cols-2 gap-6 items-start"
    >
      <img
        src={demoImage}
        alt={format(t.dolls.outfitAlt, { name: pickLang(doll.name, doll.nameVi, language) ?? doll.name })}
        className="w-full h-auto rounded bg-giay-do"
        loading="lazy"
      />
      <div>
        <h2 id="doll-outfit-title" className="font-serif text-xl md:text-2xl font-black text-muc m-0 mb-4">
          {t.dolls.whatSheWears}
        </h2>
        <ul className="space-y-3">
          {items.map((item, idx) => (
            <li key={`${item.name}-${idx}`} className="flex items-start gap-3">
              <span
                aria-hidden="true"
                className={`mt-1.5 w-2.5 h-2.5 rounded-full shrink-0 ${colors[idx % colors.length] ?? 'bg-hong-sen'}`}
              />
              <div>
                <p className="font-bold text-muc">{item.name}</p>
                {item.note && (
                  <p className="text-sm text-chu-phu leading-relaxed">{item.note}</p>
                )}
              </div>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}