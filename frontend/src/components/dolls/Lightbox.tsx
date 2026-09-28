'use client';

import { useEffect, useRef } from 'react';
import { X, ChevronLeft, ChevronRight } from 'lucide-react';
import { tr, type Language } from '../../lib/i18n';

type Props = {
  open: boolean;
  onClose: () => void;
  /** 0-based index của ảnh đang hiển thị. */
  index: number;
  images: { url: string; alt: string; caption?: string | null }[];
  onPrev: () => void;
  onNext: () => void;
  /** Ngôn ngữ cho nhãn nút (mặc định EN). */
  language?: Language;
};

/**
 * P06 — Lightbox (DOLLS-BRIEF mục 6).
 * - `<dialog>` element để được hỗ trợ a11y/focus-trap native + Esc.
 * - Esc đóng, nút X đóng, ←/→ đổi ảnh, click backdrop đóng.
 * - Khi đóng, focus trả về trigger (lưu qua `triggerRef` từ caller).
 */
export default function Lightbox({ open, onClose, index, images, onPrev, onNext, language = 'en' }: Props) {
  const t = tr(language);
  const dialogRef = useRef<HTMLDialogElement | null>(null);
  const current = images[index];

  useEffect(() => {
    const dlg = dialogRef.current;
    if (!dlg) return;
    if (open && !dlg.open) dlg.showModal();
    if (!open && dlg.open) dlg.close();
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        e.preventDefault();
        onClose();
      } else if (e.key === 'ArrowLeft') {
        e.preventDefault();
        onPrev();
      } else if (e.key === 'ArrowRight') {
        e.preventDefault();
        onNext();
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, onClose, onPrev, onNext]);

  if (!current) return null;

  return (
    <dialog
      ref={dialogRef}
      onClick={(e) => {
        // Click backdrop (không phải ảnh) → đóng.
        if (e.target === dialogRef.current) onClose();
      }}
      className="bg-transparent backdrop:bg-muc/85 backdrop:backdrop-blur-sm max-w-[min(1100px,95vw)] max-h-[95vh] p-0 border-0 outline-none"
      aria-label={t.dolls.lightbox}
    >
      <div className="relative bg-muc text-giay-do rounded-lg overflow-hidden">
        {/* Close */}
        <button
          type="button"
          onClick={onClose}
          aria-label={t.dolls.close}
          className="absolute top-3 right-3 z-10 w-10 h-10 rounded-full bg-muc/60 hover:bg-muc text-giay-do flex items-center justify-center focus:outline-none focus-visible:ring-2 focus-visible:ring-vang-non"
        >
          <X size={20} strokeWidth={1.5} />
        </button>

        {/* Prev / Next */}
        {images.length > 1 && (
          <>
            <button
              type="button"
              onClick={onPrev}
              aria-label={t.dolls.prevImage}
              className="absolute top-1/2 left-3 -translate-y-1/2 z-10 w-10 h-10 rounded-full bg-muc/60 hover:bg-muc text-giay-do flex items-center justify-center focus:outline-none focus-visible:ring-2 focus-visible:ring-vang-non"
            >
              <ChevronLeft size={22} strokeWidth={1.5} />
            </button>
            <button
              type="button"
              onClick={onNext}
              aria-label={t.dolls.nextImage}
              className="absolute top-1/2 right-3 -translate-y-1/2 z-10 w-10 h-10 rounded-full bg-muc/60 hover:bg-muc text-giay-do flex items-center justify-center focus:outline-none focus-visible:ring-2 focus-visible:ring-vang-non"
            >
              <ChevronRight size={22} strokeWidth={1.5} />
            </button>
          </>
        )}

        {/* Ảnh */}
        <img
          src={current.url}
          alt={current.alt}
          className="block max-h-[80vh] w-auto mx-auto"
        />

        {current.caption && (
          <div className="px-6 py-3 text-sm italic text-giay-do/90 text-center border-t border-giay-do/20">
            {current.caption}
          </div>
        )}
      </div>
    </dialog>
  );
}