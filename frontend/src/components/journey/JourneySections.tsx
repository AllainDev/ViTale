'use client';

import Image from 'next/image';
import { useRef, useState } from 'react';
import { ArrowRight, ArrowUpRight } from 'lucide';
import type { Translations } from '../../lib/i18n';
import { Landscape } from './Landscape';
import { SCENES } from './journeyScenes';
import { gsap, parallaxLayer, revealImage, useGSAP } from './motion';
import { MagneticButton, MorphIcon, usePrefersReducedMotion } from './ui';

type CardKey = keyof Translations['journey']['cards']['items'];
const CARDS: CardKey[] = ['trangan', 'halong', 'hue', 'hoian', 'mekong'];
const sceneIndex = (k: CardKey) => SCENES.findIndex((s) => s.id === k);

/**
 * Ảnh Unsplash (giấy phép Unsplash: dùng miễn phí, kể cả thương mại; vẫn ghi tên tác giả).
 * Đã kiểm tra từng ảnh đúng địa danh. Nguồn: unsplash.com/photos/<id>.
 */
const PHOTOS: Record<CardKey, { src: string; author: string; page: string }> = {
  trangan: { src: 'https://images.unsplash.com/photo-1545172538-171a802bd867', author: 'Just Filip', page: 'https://unsplash.com/photos/Mt1iIhkBk1I' },
  halong: { src: 'https://images.unsplash.com/photo-1668000018482-a02acf02b22a', author: 'Fuu J', page: 'https://unsplash.com/photos/TvB_S0cB2ik' },
  hue: { src: 'https://images.unsplash.com/photo-1765034841805-8330b54bfdb7', author: 'Nguyen Minh', page: 'https://unsplash.com/photos/lzjlYsMGYXg' },
  hoian: { src: 'https://images.unsplash.com/photo-1694391744914-8d82068cb46f', author: 'Rebecca N.', page: 'https://unsplash.com/photos/oBVH5LSpWXE' },
  mekong: { src: 'https://images.unsplash.com/photo-1596085245533-60589d0dac38', author: 'Hieu Do Quang', page: 'https://unsplash.com/photos/pOQ1tCiw3Tk' },
};

/* Bố cục so le kiểu tạp chí trên lưới 12 cột. */
const LAYOUT = [
  'md:col-span-7',
  'md:col-span-5 md:col-start-8 md:mt-40',
  'md:col-span-5 md:col-start-2 md:mt-20',
  'md:col-span-6 md:col-start-7 md:mt-24',
  'md:col-span-8 md:col-start-3 md:mt-10',
];

/* ─────────── Thẻ điểm đến ─────────── */

export function DestinationCards({ t, onOpen }: { t: Translations; onOpen: (sceneIndex: number) => void }) {
  const c = t.journey.cards;
  const root = useRef<HTMLElement>(null);
  const reduced = usePrefersReducedMotion();

  useGSAP(
    () => {
      if (reduced) return;
      root.current!.querySelectorAll<HTMLElement>('[data-card-frame]').forEach((el) => revealImage(el));
      root.current!.querySelectorAll<HTMLElement>('[data-card-art]').forEach((el) => parallaxLayer(el, 6, el.parentElement!));
      gsap.from(root.current!.querySelectorAll('[data-card-text]'), {
        y: 30,
        opacity: 0,
        duration: 1,
        ease: 'power3.out',
        stagger: 0.1,
        scrollTrigger: { trigger: root.current, start: 'top 75%', once: true },
      });
    },
    { scope: root, dependencies: [reduced], revertOnUpdate: true },
  );

  return (
    <section ref={root} className="mx-auto max-w-[1280px] px-5 pb-28 pt-8 md:px-10 md:pb-40" aria-labelledby="jn-cards-title">
      <div className="max-w-[40rem]">
        <p className="jn-meta text-nau-go">10 — {c.eyebrow}</p>
        <h2 id="jn-cards-title" className="jn-h2 mt-4">
          {c.title}
        </h2>
      </div>
      <ol className="m-0 mt-16 grid list-none grid-cols-1 gap-16 p-0 md:grid-cols-12 md:gap-x-6 md:gap-y-0">
        {CARDS.map((key, i) => (
          <li key={key} className={LAYOUT[i]}>
            <DestinationCard
              index={i}
              item={c.items[key]}
              scene={sceneIndex(key)}
              photo={PHOTOS[key]}
              photoLabel={c.photoBy}
              openLabel={c.open}
              onOpen={onOpen}
            />
          </li>
        ))}
      </ol>
    </section>
  );
}

function DestinationCard({
  index,
  item,
  scene,
  photo,
  photoLabel,
  openLabel,
  onOpen,
}: {
  index: number;
  item: { name: string; meta: string; line: string };
  scene: number;
  photo: { src: string; author: string; page: string };
  photoLabel: string;
  openLabel: string;
  onOpen: (i: number) => void;
}) {
  const [hover, setHover] = useState(false);
  return (
    <article
      className="group relative"
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
      onFocus={() => setHover(true)}
      onBlur={() => setHover(false)}
    >
      <div className="relative">
      <div
        data-card-frame
        className="relative aspect-[4/3] overflow-hidden rounded-[4px] bg-kem transition-[clip-path,border-radius] duration-700 [clip-path:inset(0%_0%_0%_0%_round_4px)] group-hover:[clip-path:inset(2.5%_2.5%_2.5%_2.5%_round_140px_4px_140px_4px)]"
      >
        <div data-card-art className="absolute -inset-y-[8%] inset-x-0">
          {/* Unsplash tự co ảnh qua tham số URL (w, q, auto=format) nên không cần bộ tối ưu của Next */}
          <Image
            src={`${photo.src}?auto=format&fit=crop&w=1400&q=72`}
            alt={item.name}
            fill
            unoptimized
            sizes="(min-width: 1024px) 50vw, 100vw"
            className="object-cover transition-transform duration-[1200ms] ease-[cubic-bezier(0.22,1,0.36,1)] group-hover:scale-[1.06]"
          />
        </div>
      </div>
      {/* Tranh minh hoạ cùng cảnh trên hành trình — đặt chồng góc như trang tạp chí */}
      <div
        className={`pointer-events-none absolute -bottom-6 z-10 w-[34%] overflow-hidden rounded-t-full border-[6px] border-giay-vang shadow-[0_18px_36px_-22px_rgba(44,41,35,0.5)] transition-transform duration-700 group-hover:-translate-y-2 ${
          index % 2 === 0 ? '-left-3 md:-left-6' : '-right-3 md:-right-6'
        }`}
        aria-hidden="true"
      >
        <div className="aspect-[3/4]">
          <Landscape scene={scene} lit className="h-full w-full" align="xMidYMax" />
        </div>
      </div>
      </div>
      <p className="mt-8 text-[11px] text-nau-go/80">
        {photoLabel}{' '}
        <a href={photo.page} target="_blank" rel="noopener noreferrer" className="relative z-20 underline underline-offset-2 hover:text-hong-sen">
          {photo.author} / Unsplash
        </a>
      </p>
      <div data-card-text className="mt-3 grid grid-cols-[auto_1fr] items-start gap-x-5">
        <span className="font-serif text-4xl font-extralight leading-none text-dat-nung tabular-nums md:text-5xl">{String(index + 1).padStart(2, '0')}</span>
        <div>
          <p className="jn-meta text-nau-go">{item.meta}</p>
          <h3 className="mt-1 font-serif text-[clamp(1.6rem,1.2rem+1.2vw,2.3rem)] font-light uppercase tracking-[0.12em] !text-muc transition-transform duration-500 group-hover:translate-x-1.5">
            {item.name}
          </h3>
          <p className="mt-1 font-serif text-lg font-light italic text-muc/80">“{item.line}”</p>
          <button
            type="button"
            onClick={() => onOpen(scene)}
            className="mt-4 inline-flex min-h-11 items-center gap-3 text-[13px] font-bold uppercase tracking-[0.16em] text-muc after:absolute after:inset-0 after:content-['']"
          >
            <span className="jn-underline pb-1">{openLabel}</span>
            <span className="relative inline-block h-px w-8 bg-muc/40 transition-all duration-500 group-hover:w-14 group-hover:bg-hong-sen" aria-hidden="true" />
            <MorphIcon icon={hover ? ArrowUpRight : ArrowRight} size={18} strokeWidth={1.8} className="text-hong-sen" />
          </button>
        </div>
      </div>
    </article>
  );
}

/* ─────────── Câu chuyện (nối sang sản phẩm ViTale) ─────────── */

type StoryKey = 'dolls' | 'passport' | 'guide';

export function JourneyStories({ t, onGo }: { t: Translations; onGo: (k: StoryKey) => void }) {
  const s = t.journey.stories;
  const root = useRef<HTMLElement>(null);
  const reduced = usePrefersReducedMotion();
  useGSAP(
    () => {
      if (reduced) return;
      gsap.from(root.current!.querySelectorAll('[data-story]'), {
        y: 40,
        opacity: 0,
        duration: 1,
        ease: 'power3.out',
        stagger: 0.14,
        scrollTrigger: { trigger: root.current, start: 'top 75%', once: true },
      });
    },
    { scope: root, dependencies: [reduced], revertOnUpdate: true },
  );
  const items: StoryKey[] = ['dolls', 'passport', 'guide'];
  return (
    <section ref={root} className="border-t border-muc/15 bg-kem" aria-labelledby="jn-stories-title">
      <div className="mx-auto grid max-w-[1280px] grid-cols-1 gap-12 px-5 py-24 md:grid-cols-12 md:gap-6 md:px-10 md:py-32">
        <div className="md:col-span-4">
          <p className="jn-meta text-nau-go">11 — {s.eyebrow}</p>
          <h2 id="jn-stories-title" className="jn-h2 mt-4">
            {s.title}
          </h2>
          <p className="mt-4 max-w-[32ch] text-nau-go">{s.lead}</p>
        </div>
        <ol className="m-0 list-none p-0 md:col-span-7 md:col-start-6">
          {items.map((k, i) => (
            <li key={k} data-story className="border-t border-muc/15 last:border-b">
              <StoryRow index={i} title={s[k].title} text={s[k].text} cta={s[k].cta} onClick={() => onGo(k)} />
            </li>
          ))}
        </ol>
      </div>
    </section>
  );
}

function StoryRow({ index, title, text, cta, onClick }: { index: number; title: string; text: string; cta: string; onClick: () => void }) {
  const [hover, setHover] = useState(false);
  return (
    <div
      className="group relative grid grid-cols-[3rem_1fr] gap-x-4 py-8 md:grid-cols-[4rem_1fr_auto] md:items-center"
      onMouseEnter={() => setHover(true)}
      onMouseLeave={() => setHover(false)}
    >
      <span className="font-serif text-2xl font-extralight text-dat-nung tabular-nums">{String(index + 1).padStart(2, '0')}</span>
      <div>
        <h3 className="font-serif text-[1.9rem] font-light leading-tight !text-muc transition-transform duration-500 group-hover:translate-x-2">{title}</h3>
        <p className="mt-2 max-w-[44ch] text-nau-go">{text}</p>
      </div>
      <button
        type="button"
        onClick={onClick}
        onFocus={() => setHover(true)}
        onBlur={() => setHover(false)}
        className="col-start-2 mt-4 inline-flex min-h-11 items-center gap-2 justify-self-start text-[13px] font-bold uppercase tracking-[0.16em] text-hong-sen after:absolute after:inset-0 after:content-[''] md:col-start-3 md:mt-0"
      >
        <span className="jn-underline pb-1">{cta}</span>
        <MorphIcon icon={hover ? ArrowUpRight : ArrowRight} size={18} strokeWidth={1.8} />
      </button>
    </div>
  );
}

/* ─────────── Lời mời cuối ─────────── */

export function JourneyClosing({ t, onGo }: { t: Translations; onGo: () => void }) {
  const c = t.journey.closing;
  const root = useRef<HTMLElement>(null);
  const reduced = usePrefersReducedMotion();
  useGSAP(
    () => {
      if (reduced) return;
      gsap.from(root.current!.querySelectorAll('[data-close-line]'), {
        yPercent: 110,
        duration: 1.2,
        ease: 'power3.out',
        stagger: 0.12,
        scrollTrigger: { trigger: root.current, start: 'top 70%', once: true },
      });
      gsap.from(root.current!.querySelectorAll('[data-close-item]'), {
        y: 24,
        opacity: 0,
        duration: 1,
        delay: 0.4,
        ease: 'power3.out',
        scrollTrigger: { trigger: root.current, start: 'top 70%', once: true },
      });
      const art = root.current!.querySelector('[data-close-art]');
      if (art) parallaxLayer(art, 8, root.current!);
    },
    { scope: root, dependencies: [reduced], revertOnUpdate: true },
  );
  return (
    <section ref={root} className="relative overflow-hidden" aria-labelledby="jn-close-title">
      <div className="relative z-10 mx-auto flex max-w-[1280px] flex-col items-center px-5 pb-10 pt-28 text-center md:pt-36">
        <p className="jn-meta text-nau-go" data-close-item>
          12 — ViTale
        </p>
        <h2 id="jn-close-title" className="jn-display mt-4 !text-[clamp(2.8rem,1.6rem+5vw,6.5rem)]">
          <span className="block overflow-hidden pb-[0.08em]">
            <span data-close-line className="block">
              {c.title}
            </span>
          </span>
        </h2>
        <p className="mt-5 max-w-[42ch] text-lg text-nau-go" data-close-item>
          {c.text}
        </p>
        <div className="mt-9" data-close-item>
          <MagneticButton onClick={onGo}>
            {c.cta}
            <MorphIcon icon={ArrowRight} size={16} strokeWidth={2} />
          </MagneticButton>
        </div>
      </div>
      <div className="relative h-[36vh] min-h-[220px]" aria-hidden="true">
        <div data-close-art className="absolute -inset-y-[10%] inset-x-0">
          <Landscape scene={SCENES.length - 1} lit className="h-full w-full" align="xMidYMax" />
        </div>
        <div className="absolute inset-x-0 top-0 h-1/2 bg-gradient-to-b from-giay-vang to-transparent" />
      </div>
    </section>
  );
}
