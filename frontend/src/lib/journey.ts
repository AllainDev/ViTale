/**
 * Journey (Hành trình theo mùa) — dữ liệu tour đọc từ src/content/journey/*.json lúc build.
 * 3 miền × 4 mùa = 12 tour, mỗi tour 4 điểm. Chỉ tour `published` mới hiện trên web và được build trang.
 * Mỗi điểm có 5 giác quan gắn ngũ hành (Đông y ngũ quan), đi theo vòng tương sinh Mộc → Hỏa → Thổ → Kim → Thủy.
 * Đặc tả: Claude Doc "Đặc tả trang Hành trình bốn mùa — ViTale".
 */
import northSpring from '../content/journey/north-spring.json';
import type { Lang } from './routes';

export type Region = 'north' | 'central' | 'south';
export type Season = 'spring' | 'summer' | 'autumn' | 'winter';
export type Sense = 'sight' | 'hearing' | 'smell' | 'taste' | 'touch';
export type Element = 'moc' | 'hoa' | 'tho' | 'kim' | 'thuy';
export type Localized = { en: string; vi: string };

/** Vòng tương sinh — thứ tự xoay của bánh xe ngũ hành. */
export const ELEMENTS: Element[] = ['moc', 'hoa', 'tho', 'kim', 'thuy'];

/** Ngũ hành ⇒ giác quan (ngũ quan Đông y: Mộc–mắt, Hỏa–lưỡi, Thổ–tay, Kim–mũi, Thủy–tai) + màu + chữ Hán. */
export const ELEMENT_INFO: Record<Element, { sense: Sense; glyph: string; color: string; scene: string }> = {
  moc: { sense: 'sight', glyph: '木', color: '#5DBB7A', scene: '#2C6A45 0%,#15261C 55%,#0F1512 100%' },
  hoa: { sense: 'taste', glyph: '火', color: '#F0644B', scene: '#7A2416 0%,#2A0F0B 55%,#140908 100%' },
  tho: { sense: 'touch', glyph: '土', color: '#E3B547', scene: '#7A5A18 0%,#2B2210 55%,#15110A 100%' },
  kim: { sense: 'smell', glyph: '金', color: '#E6E1D6', scene: '#4C4B55 0%,#24232B 55%,#121216 100%' },
  thuy: { sense: 'hearing', glyph: '水', color: '#5AA9E6', scene: '#1D4A7A 0%,#0E1F35 55%,#080F1A 100%' },
};

export interface JourneyImage {
  /** null = chưa có ảnh thật ⇒ hiện ô giữ chỗ. */
  src: string | null;
  caption: Localized;
  /** Nguồn + giấy phép, ví dụ "Ảnh: Nguyễn A / CC BY-SA 4.0". */
  credit: string | null;
}

export interface Highlight {
  sense: Sense;
  /** slug điểm trong tour; null = điểm nhấn chung của tour (vd. món của tour). */
  stop: string | null;
  title: Localized;
  text: Localized;
  image: JourneyImage;
  /** Màn con mở từ điểm nhấn (chỉ hiện nút khi màn đó đã có). */
  action: 'experience' | 'kitchen' | null;
}

export interface StopSense {
  element: Element;
  title: Localized;
  text: Localized;
  /** Câu Tấm nói khi vòng xoay tới giác quan này (MP3 sinh bởi scripts/gen-journey-tts.ts). */
  tam: Localized;
  image: JourneyImage;
}

export interface Stop {
  slug: string;
  /** Slug điểm check-in (Checkpoint) — tem Hộ chiếu dùng chung với điểm này. */
  checkpointSlug: string;
  /** Mã tỉnh (34 đơn vị) — mở thẳng điểm trong Hộ chiếu. */
  province: string;
  area: Localized;
  name: Localized;
  teaser: Localized;
  /** Lời mở đầu của Tấm khi vào trang. */
  tamStory: Localized;
  weather: Localized;
  gallery: JourneyImage[];
  /** Đúng 5 mục, theo thứ tự ELEMENTS. */
  senses: StopSense[];
  sources: string[];
}

export interface Tour {
  slug: string;
  region: Region;
  season: Season;
  published: boolean;
  name: Localized;
  intro: Localized;
  cover: JourneyImage;
  dish: string | null;
  highlights: Highlight[];
  stops: Stop[];
}

export const REGIONS: Region[] = ['north', 'central', 'south'];
export const SEASONS: Season[] = ['spring', 'summer', 'autumn', 'winter'];

/** Tháng (1–12) ⇒ mùa: Xuân 2–4 · Hạ 5–8 · Thu 9–11 · Đông 12–1. */
export function seasonForMonth(month: number): Season {
  if (month >= 2 && month <= 4) return 'spring';
  if (month >= 5 && month <= 8) return 'summer';
  if (month >= 9 && month <= 11) return 'autumn';
  return 'winter';
}

/** Tháng hiện tại theo giờ Việt Nam (UTC+7), 1–12. */
export function currentMonthVn(now: Date = new Date()): number {
  return new Date(now.getTime() + 7 * 3600_000).getUTCMonth() + 1;
}

const ALL_TOURS: Tour[] = [northSpring as Tour];

/** Tour đã xuất bản — nguồn duy nhất cho trang, sitemap và generateStaticParams. */
export const TOURS: Tour[] = ALL_TOURS.filter((t) => t.published);

export const toursOfRegion = (region: Region): Tour[] =>
  SEASONS.map((s) => TOURS.find((t) => t.region === region && t.season === s)).filter((t): t is Tour => !!t);

export const regionHasTours = (region: Region): boolean => TOURS.some((t) => t.region === region);

export const findTour = (slug: string | null | undefined): Tour | undefined => TOURS.find((t) => t.slug === slug);

export function findStop(tourSlug: string | null | undefined, stopSlug: string | null | undefined): { tour: Tour; stop: Stop; index: number } | undefined {
  const tour = findTour(tourSlug);
  if (!tour) return undefined;
  const index = tour.stops.findIndex((s) => s.slug === stopSlug);
  return index < 0 ? undefined : { tour, stop: tour.stops[index], index };
}

/** `/{lang}/journey`, `/{lang}/journey/{tour}`, `/{lang}/journey/{tour}/{stop}`. */
export function journeyPath(lang: Lang, tour?: string, stop?: string): string {
  return `/${lang}/journey${tour ? `/${tour}` : ''}${tour && stop ? `/${stop}` : ''}`;
}

/** Phần sau `/{lang}/journey` của đường dẫn ⇒ slug tour / điểm (thiếu ⇒ undefined). */
export function parseJourneyPath(pathname: string | null | undefined): { tour?: string; stop?: string } {
  const m = /^\/(?:en|vi)\/journey(?:\/([^/?#]+))?(?:\/([^/?#]+))?\/?$/.exec(pathname ?? '');
  if (!m) return {};
  return { tour: m[1] ? decodeURIComponent(m[1]) : undefined, stop: m[2] ? decodeURIComponent(m[2]) : undefined };
}

export const pick = (v: Localized, lang: Lang): string => (lang === 'vi' ? v.vi : v.en);

/** Khoá localStorage nhớ miền khách đã chọn (lần đầu vào trang chưa có ⇒ hiện màn chọn miền). */
export const REGION_STORAGE_KEY = 'vitale_journey_region';

/** Tắt tiếng Tấm kể trong Hành trình — cờ riêng, không dùng chung với giọng chatbot. */
export const TAM_MUTE_KEY = 'vitale.journeyTamMuted';

/** Khoá clip giọng Tấm trong JOURNEY_SPEECH (src/content/journeySpeech.ts). */
export const speechKey = (tour: string, stop: string, key: 'intro' | Element, lang: Lang) => `${tour}/${stop}/${key}/${lang}`;
