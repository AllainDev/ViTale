'use client';

import { useState } from 'react';
import { DestinationPopup } from '@/components/destinations/DestinationPopup';
import { tr } from '@/lib/i18n';
import type { AdminCheckpointDetail } from '@/lib/adminCheckpoints';
import type { ProvinceDetail } from '@/lib/destinationsApi';

/** Đổi chi tiết admin ⇒ đúng hình dạng API công khai (thiếu bản VI ⇒ dùng EN, như DestinationService). */
function toPublic(d: AdminCheckpointDetail, lang: 'vi' | 'en'): ProvinceDetail {
  const pick = (en: string | null, vi: string | null) => (lang === 'vi' && vi?.trim() ? vi : en);
  return {
    provinceCode: d.provinceCode ?? '',
    name: d.regionName,
    destinations: [{
      id: d.id, name: pick(d.name, d.nameVi) ?? d.name, placeType: d.placeType,
      latitude: d.latitude, longitude: d.longitude, radiusMeters: d.radius,
      summary: pick(d.summaryEn, d.summaryVi), story: pick(d.storyEn, d.storyVi),
      images: d.images.map((i) => ({
        url: i.url, thumbUrl: i.thumbUrl, width: i.width, height: i.height,
        alt: pick(i.altEn, i.altVi), credit: i.credit, license: i.license, sourceUrl: i.sourceUrl,
      })),
    }],
  };
}

/** V3-18 mục 6: "Xem trước như khách" — popup V3-12 với dữ liệu chưa công khai (đọc từ API admin). */
export function GuestPreview({ detail, onClose }: { detail: AdminCheckpointDetail; onClose: () => void }) {
  const [lang, setLang] = useState<'vi' | 'en'>('vi');
  return (
    <div className="fixed inset-0 z-[60] bg-[#F5F3EF]" role="presentation">
      <div className="absolute left-4 top-4 z-50 flex items-center gap-2 rounded-full bg-white px-2 py-1 text-sm shadow">
        <span className="px-2 text-gray-500">Xem trước như khách</span>
        {(['vi', 'en'] as const).map((l) => (
          <button key={l} type="button" onClick={() => setLang(l)} aria-pressed={lang === l}
            className={`rounded-full px-3 py-1 ${lang === l ? 'bg-emerald-600 text-white' : 'text-gray-700 hover:bg-gray-100'}`}>
            {l.toUpperCase()}
          </button>
        ))}
      </div>
      <DestinationPopup
        key={lang}
        provinceName={detail.regionName}
        detail={toPublic(detail, lang)}
        initialId={detail.id}
        loading={false}
        error={false}
        language={lang}
        isAuthenticated={false}
        reducedMotion={false}
        t={tr(lang).journey.map}
        onClose={onClose}
      />
    </div>
  );
}
