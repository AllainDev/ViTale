'use client';

import { useRef, useState } from 'react';
import { ChevronLeft, ChevronRight, Maximize2 } from 'lucide-react';
import Lightbox from '../../dolls/Lightbox';
import { format, type Language, type Translations } from '../../../lib/i18n';
import type { DestinationImage } from '../../../lib/destinationsApi';

const SWIPE_PX = 40;

interface Props { images: DestinationImage[]; name: string; t: Translations['journey']['map']['popup']; language: Language }

/** V3-12: ảnh điểm đến — vuốt / ←→ / nút, bấm mở Lightbox, luôn ghi tác giả + giấy phép. */
export function PhotosTab({ images, name, t, language }: Props) {
  const [i, setI] = useState(0);
  const [open, setOpen] = useState(false);
  const startX = useRef<number | null>(null);
  if (images.length === 0) return <p className="py-8 text-center text-sm text-nau-go">{t.noPhotos}</p>;

  const n = images.length;
  const go = (d: number) => setI((v) => (v + d + n) % n);
  const img = images[Math.min(i, n - 1)];

  return (
    <div>
      <div
        className="relative overflow-hidden rounded-xl bg-muc/5"
        style={{ aspectRatio: '3 / 2' }}
        tabIndex={0}
        aria-roledescription="carousel"
        aria-label={name}
        onKeyDown={(e) => { if (e.key === 'ArrowLeft') go(-1); if (e.key === 'ArrowRight') go(1); }}
        onPointerDown={(e) => { startX.current = e.clientX; }}
        onPointerUp={(e) => {
          if (startX.current === null) return;
          const dx = e.clientX - startX.current;
          startX.current = null;
          if (Math.abs(dx) >= SWIPE_PX) go(-Math.sign(dx));
        }}
      >
        {/* eslint-disable-next-line @next/next/no-img-element -- site static export, ảnh R2 đã có thumb/full */}
        <img
          src={img.url}
          srcSet={img.thumbUrl ? `${img.thumbUrl} 480w, ${img.url} 1600w` : undefined}
          sizes="(min-width: 768px) 40vw, 100vw"
          width={img.width}
          height={img.height}
          alt={img.alt ?? name}
          loading="lazy"
          draggable={false}
          className="h-full w-full select-none object-cover"
        />
        <button type="button" onClick={() => setOpen(true)} aria-label={t.openPhoto}
          className="absolute right-2 top-2 flex h-11 w-11 items-center justify-center rounded-full bg-white/85 text-muc shadow-sm hover:bg-white focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
          <Maximize2 className="h-4 w-4" strokeWidth={1.75} />
        </button>
        {n > 1 && (
          <>
            <button type="button" onClick={() => go(-1)} aria-label={t.prev}
              className="absolute left-2 top-1/2 flex h-11 w-11 -translate-y-1/2 items-center justify-center rounded-full bg-white/85 text-muc shadow-sm hover:bg-white focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
              <ChevronLeft className="h-5 w-5" strokeWidth={1.75} />
            </button>
            <button type="button" onClick={() => go(1)} aria-label={t.next}
              className="absolute right-2 top-1/2 flex h-11 w-11 -translate-y-1/2 items-center justify-center rounded-full bg-white/85 text-muc shadow-sm hover:bg-white focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
              <ChevronRight className="h-5 w-5" strokeWidth={1.75} />
            </button>
          </>
        )}
      </div>
      <div className="mt-2 flex items-start justify-between gap-3 text-xs text-nau-go">
        <p className="min-w-0">
          {img.alt && <span className="block text-muc">{img.alt}</span>}
          {img.sourceUrl
            ? <a href={img.sourceUrl} target="_blank" rel="noopener noreferrer" className="underline decoration-muc/30 underline-offset-2 hover:text-muc">{format(t.photoCredit, { credit: img.credit, license: img.license })}</a>
            : format(t.photoCredit, { credit: img.credit, license: img.license })}
        </p>
        {n > 1 && <span className="shrink-0 tabular-nums" aria-live="polite">{i + 1} / {n}</span>}
      </div>
      {open && (
      <Lightbox
        open
        onClose={() => setOpen(false)}
        index={i}
        images={images.map((x) => ({ url: x.url, alt: x.alt ?? name, caption: format(t.photoCredit, { credit: x.credit, license: x.license }) }))}
        onPrev={() => go(-1)}
        onNext={() => go(1)}
        language={language}
      />
      )}
    </div>
  );
}
