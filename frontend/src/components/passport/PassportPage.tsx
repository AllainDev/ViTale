import type { ReactNode } from 'react';

/** V3-13: một trang giấy của hộ chiếu. `side` quyết định bóng gáy (trang trái bóng bên phải, ngược lại). */
export function PassportPage({ side = 'right', tone = 'paper', children }: { side?: 'left' | 'right'; tone?: 'paper' | 'cover'; children?: ReactNode }) {
  const spine = side === 'left'
    ? 'md:rounded-l-2xl md:rounded-r-none md:shadow-[inset_-16px_0_18px_-16px_rgba(43,39,35,.28)]'
    : 'md:rounded-r-2xl md:rounded-l-none md:shadow-[inset_16px_0_18px_-16px_rgba(43,39,35,.28)]';
  return (
    <section className={`h-full overflow-y-auto rounded-2xl border px-4 py-5 sm:px-6 md:px-8 md:py-7 ${tone === 'cover' ? 'border-xanh-la bg-xanh-la text-kem dark:border-vang-non/25' : 'border-nau-go/15 bg-giay-vang text-muc'} ${spine}`}>
      {children}
    </section>
  );
}
