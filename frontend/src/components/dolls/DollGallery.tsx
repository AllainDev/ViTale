'use client';

import { useCallback, useRef, useState } from 'react';
import { format, tr, type Language } from '../../lib/i18n';
import { pickLang } from './types';
import type { DollImage } from './types';
import Lightbox from './Lightbox';

type Props = {
  images: DollImage[];
  language: Language;
};

/**
 * P06 — Gallery + Lightbox (DOLLS-BRIEF mục 5 + 6).
 * - Ảnh chính 4:5, có `width/height` ngăn CLS, `loading="eager"` + `fetchpriority="high"` cho ảnh đầu.
 * - Thumbnails là `<button aria-label="Show image N of M: <caption>" aria-current="true">`.
 * - Phím ←/→ khi focus trong gallery đổi ảnh.
 * - Mobile: scroll-snap horizontal + chấm chỉ vị trí (CSS ở globals.css).
 * - Lightbox mở qua click vào ảnh chính. Focus trả về nút đã mở.
 */
export default function DollGallery({ images, language }: Props) {
  const t = tr(language);
  const [index, setIndex] = useState(0);
  const [lightboxOpen, setLightboxOpen] = useState(false);
  const triggerRef = useRef<HTMLButtonElement | null>(null);

  const goTo = useCallback((i: number) => {
    setIndex(((i % images.length) + images.length) % images.length);
  }, [images.length]);

  const prev = useCallback(() => goTo(index - 1), [index, goTo]);
  const next = useCallback(() => goTo(index + 1), [index, goTo]);

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'ArrowLeft') {
      e.preventDefault();
      prev();
    } else if (e.key === 'ArrowRight') {
      e.preventDefault();
      next();
    }
  };

  if (images.length === 0) return null;

  const current = images[index]!;
  const currentAlt = pickLang(current.altEn, current.altVi, language);
  const currentCaption = pickLang(current.captionEn ?? null, current.captionVi ?? null, language);

  return (
    <section
      className="space-y-3"
      aria-label={t.dolls.gallery}
      onKeyDown={onKeyDown}
    >
      {/* Ảnh chính */}
      <button
        ref={triggerRef}
        type="button"
        onClick={() => setLightboxOpen(true)}
        className="block w-full aspect-[4/5] bg-giay-do-dam rounded overflow-hidden focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen"
        aria-label={format(t.dolls.openImage, { n: index + 1, total: images.length })}
      >
        <img
          src={current.url}
          alt={currentAlt}
          width={800}
          height={1000}
          loading={index === 0 ? 'eager' : 'lazy'}
          fetchPriority={index === 0 ? 'high' : 'auto'}
          className="w-full h-full object-cover"
        />
      </button>

      {/* Caption */}
      {currentCaption && (
        <p className="text-xs text-chu-phu italic text-center">{currentCaption}</p>
      )}

      {/* Thumbnails */}
      {images.length > 1 && (
        <ul
          className="doll-thumbs flex gap-2 overflow-x-auto pb-1"
          aria-label={t.dolls.galleryThumbs}
        >
          {images.map((img, i) => {
            const alt = pickLang(img.altEn, img.altVi, language);
            const caption = pickLang(img.captionEn ?? null, img.captionVi ?? null, language);
            const isCurrent = i === index;
            return (
              <li key={img.url + i} className="shrink-0">
                <button
                  type="button"
                  onClick={() => goTo(i)}
                  aria-current={isCurrent ? 'true' : 'false'}
                  aria-label={format(t.dolls.showImage, { n: i + 1, total: images.length, label: caption || alt })}
                  className={`relative w-16 h-16 rounded overflow-hidden border-2 transition-all focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen ${
                    isCurrent ? 'border-hong-sen ring-2 ring-hong-sen/30' : 'border-transparent hover:border-hong-phan'
                  }`}
                >
                  <img
                    src={img.url}
                    alt=""
                    className="w-full h-full object-cover"
                    loading="lazy"
                  />
                </button>
              </li>
            );
          })}
        </ul>
      )}

      <Lightbox
        open={lightboxOpen}
        onClose={() => {
          setLightboxOpen(false);
          // Trả focus về nút đã mở lightbox.
          requestAnimationFrame(() => triggerRef.current?.focus({ preventScroll: true }));
        }}
        index={index}
        images={images.map((i) => ({ url: i.url, alt: pickLang(i.altEn, i.altVi, language), caption: pickLang(i.captionEn ?? null, i.captionVi ?? null, language) }))}
        onPrev={prev}
        onNext={next}
        language={language}
      />
    </section>
  );
}