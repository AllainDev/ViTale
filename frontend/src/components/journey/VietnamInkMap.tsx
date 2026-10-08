'use client';

import dynamic from 'next/dynamic';
import type { Translations } from '../../lib/i18n';
import { useLanguage } from '../../context/LanguageContext';

// Bản đồ nằm dưới màn hình đầu ⇒ tải động, không SSR (d3-geo + 34 path chỉ cần ở trình duyệt).
const DestinationMap = dynamic(() => import('../destinations/DestinationMap'), {
  ssr: false,
  loading: () => <div className="h-[125svw] w-full md:h-[min(100svh,1100px)]" aria-hidden="true" />,
});

/**
 * 09 — Destinations (V3-12): bỏ danh sách bên trái, bản đồ 34 tỉnh tràn hết chiều ngang.
 * Tỉnh có điểm đến bấm được ⇒ popup Ảnh / Vị trí & GPS / Câu chuyện. Có Hoàng Sa, Trường Sa (Việt Nam).
 */
export function VietnamInkMap({ t }: { t: Translations }) {
  const m = t.journey.map;
  const { language } = useLanguage();
  return (
    <section id="jn-map" className="relative py-24 md:py-32" aria-labelledby="jn-map-title">
      <div className="mx-auto max-w-[1280px] px-5 md:px-10">
        <p className="jn-meta text-nau-go">09 — {m.eyebrow}</p>
        <h2 id="jn-map-title" className="jn-h2 mt-4 max-w-[18ch]">{m.title}</h2>
        <p className="mt-4 max-w-[48ch] text-nau-go">{m.lead}</p>
      </div>
      <div className="mt-10">
        <DestinationMap t={m} language={language === 'vi' ? 'vi' : 'en'} />
      </div>
    </section>
  );
}

export default VietnamInkMap;
