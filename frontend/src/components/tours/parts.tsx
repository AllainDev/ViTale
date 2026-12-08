'use client';

import { ImageIcon } from 'lucide-react';
import { pick, type JourneyImage } from '@/lib/journey';
import type { Lang } from '@/lib/routes';
import { tr } from '@/lib/i18n';

/** Ảnh thật nếu có `src`, không thì ô giữ chỗ ghi chú thích (để biết cần ảnh gì). */
export function Photo({ image, lang, className = '', showCaption = false }: { image: JourneyImage; lang: Lang; className?: string; showCaption?: boolean }) {
  const caption = pick(image.caption, lang);
  return (
    <figure className={`relative overflow-hidden bg-hong-nhat ${className}`}>
      {image.src ? (
        // eslint-disable-next-line @next/next/no-img-element -- ảnh nội dung tĩnh, kích thước do khung quyết định
        <img src={image.src} alt={caption} loading="lazy" className="h-full w-full object-cover" />
      ) : (
        <div role="img" aria-label={caption} className="flex h-full w-full flex-col items-center justify-center gap-2 p-3 text-center text-chu-phu">
          <ImageIcon aria-hidden className="h-6 w-6" />
          <span className="text-xs">{tr(lang).tours.photoSoon} · {caption}</span>
        </div>
      )}
      {showCaption && (image.src || image.credit) && (
        <figcaption className="absolute inset-x-0 bottom-0 bg-gradient-to-t from-black/60 to-transparent px-3 pb-2 pt-6 text-xs text-white">
          {caption}{image.credit ? ` · ${image.credit}` : ''}
        </figcaption>
      )}
    </figure>
  );
}
