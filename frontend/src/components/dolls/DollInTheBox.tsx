'use client';

import { Check } from 'lucide-react';
import type { Language, Translations } from '../../lib/i18n';
import { pickLang } from './types';
import type { DollDetail } from './types';

type Props = {
  doll: DollDetail;
  t: Translations;
  language: Language;
};

/**
 * P06 — Khối "In the box" (DOLLS-BRIEF mục 5).
 * - Ảnh: slug = nang-tam → `nang-tam-trong-hop.webp`; ngược lại: ảnh gallery đầu.
 * - Checklist accessories với icon Check màu xanh-ngoc, song ngữ EN/VI.
 */
export default function DollInTheBox({ doll, t, language }: Props) {
  if (doll.accessories.length === 0) return null;

  const img = doll.slug === 'nang-tam'
    ? '/images/dolls/nang-tam/nang-tam-trong-hop.webp'
    : doll.images[0]?.url ?? '';
  if (!img) return null;

  return (
    <section
      data-reveal=""
      aria-labelledby="doll-box-title"
      className="bg-white border border-hong-phan/40 rounded-2xl p-6 md:p-8 grid grid-cols-1 md:grid-cols-2 gap-6 items-start"
    >
      <img
        src={img}
        alt={doll.slug === 'nang-tam' ? 'Nàng Tấm in her windowed gift box' : 'In the box'}
        className="w-full h-auto rounded bg-giay-do-dam"
        loading="lazy"
      />
      <div>
        <h2 id="doll-box-title" className="font-serif text-xl md:text-2xl font-black text-muc m-0 mb-4">
          {t.dolls.inTheBox}
        </h2>
        <ul className="space-y-2">
          {doll.accessories.map((acc, idx) => {
            const en = (acc.en ?? '').trim();
            const vi = (acc.vi ?? '').trim();
            const primary = language === 'vi' ? vi || en : en || vi;
            const secondary = language === 'vi' ? (en && en !== primary ? en : null) : (vi && vi !== primary ? vi : null);
            return (
              <li key={idx} className="flex items-start gap-2">
                <Check
                  size={18}
                  strokeWidth={2}
                  className="mt-0.5 shrink-0 text-xanh-ngoc"
                  aria-hidden="true"
                />
                <div>
                  <p className="text-muc text-sm">{primary}</p>
                  {secondary && <p className="text-xs text-chu-phu">{secondary}</p>}
                </div>
              </li>
            );
          })}
        </ul>
      </div>
    </section>
  );
}