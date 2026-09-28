'use client';

import type { Language, Translations } from '../../lib/i18n';
import { pickLang } from './types';
import type { DollDetail } from './types';

type Props = {
  doll: DollDetail;
  t: Translations;
  language: Language;
};

/**
 * P06 — Bảng thông tin (DOLLS-BRIEF mục 5).
 * ≥768px: <dl> 2 cột. <768px: mỗi dòng là <details> (accordion).
 * Dòng rỗng → ẨN (không hiện "N/A").
 */
type Row = {
  key: string;
  label: string;
  value: string | null;
};

export default function DollFacts({ doll, t, language }: Props) {
  const material = pickLang(doll.materialEn, doll.materialVi, language);
  const care = pickLang(doll.careEn, doll.careVi, language);

  const rows: Row[] = [
    { key: 'material', label: t.dolls.material, value: material },
    { key: 'madeIn', label: t.dolls.madeIn, value: doll.region },
    {
      key: 'height',
      label: t.dolls.height,
      value:
        doll.heightCm != null
          ? new Intl.NumberFormat(language === 'vi' ? 'vi-VN' : 'en-US', { maximumFractionDigits: 1 }).format(doll.heightCm) + ' cm'
          : null,
    },
    {
      key: 'weight',
      label: t.dolls.weight,
      value:
        doll.weightGrams != null
          ? new Intl.NumberFormat(language === 'vi' ? 'vi-VN' : 'en-US').format(doll.weightGrams) + ' g'
          : null,
    },
    { key: 'care', label: t.dolls.care, value: care },
  ].filter((r) => r.value != null && r.value.trim() !== '');

  if (rows.length === 0) return null;

  return (
    <section
      data-reveal=""
      aria-labelledby="doll-facts-title"
      className="bg-white border border-hong-phan/40 rounded-2xl p-6 md:p-8"
    >
      <h2 id="doll-facts-title" className="font-serif text-xl md:text-2xl font-black text-muc m-0 mb-4">
        {t.dolls.details}
      </h2>

      {/* Desktop: <dl> 2 cột */}
      <dl className="hidden md:grid grid-cols-2 gap-x-8 gap-y-3 text-sm">
        {rows.map((r) => (
          <div key={r.key} className="flex flex-col gap-0.5 border-b border-hong-phan/30 pb-2">
            <dt className="text-xs text-chu-phu uppercase tracking-wider font-semibold">{r.label}</dt>
            <dd className="text-muc">{r.value}</dd>
          </div>
        ))}
      </dl>

      {/* Mobile: <details> từng dòng */}
      <div className="md:hidden space-y-2">
        {rows.map((r) => (
          <details key={r.key} className="group border-b border-hong-phan/30 pb-2">
            <summary className="flex justify-between items-center cursor-pointer list-none">
              <span className="text-xs text-chu-phu uppercase tracking-wider font-semibold">{r.label}</span>
              <span aria-hidden="true" className="text-hong-sen text-xs group-open:rotate-180 transition-transform">▼</span>
            </summary>
            <p className="mt-1 text-sm text-muc">{r.value}</p>
          </details>
        ))}
      </div>
    </section>
  );
}