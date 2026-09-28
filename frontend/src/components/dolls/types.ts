// P04 — Type contracts cho màn hình Búp bê (D10).
// camelCase, khớp với CollectionItemDto / ProductDetailDto trả về từ backend (xem
// backend/Application/DTOs/Products/CollectionItemDto.cs và ProductDetailDto.cs).

export type DollImage = {
  url: string;
  altEn: string;
  altVi: string;
  captionEn?: string | null;
  captionVi?: string | null;
};

export type OutfitItem = {
  name: string;
  note?: string | null;
};

export type LocalizedText = {
  en: string;
  vi: string;
};

/** Một dòng trong danh sách (`GET /api/v1/collections`). */
export type DollSummary = {
  id: string;
  slug: string | null;
  title: string;            // EN / tên dùng chung
  vietnameseTitle: string; // VI
  price: string | null;
  region: string | null;
  material: string | null;
  image: string | null;           // ảnh chính (ImageUrl hoặc ảnh sort_order 0)
  secondaryImage: string | null;  // ảnh sort_order 1
  subtitleEn: string | null;
  subtitleVi: string | null;
  stampText: string | null;
  productType: string;            // 'Doll' | 'PassportCover' | ...
  isHighlight: boolean;
};

/** Chi tiết búp bê (`GET /api/v1/collections/{slug}`). */
export type DollDetail = {
  id: string;
  slug: string;
  name: string;
  nameVi: string | null;
  subtitleEn: string | null;
  subtitleVi: string | null;
  descriptionEn: string | null;
  descriptionVi: string | null;
  storyEn: string | null;
  storyVi: string | null;
  stampText: string | null;
  price: string | null;
  region: string | null;
  materialEn: string | null;
  materialVi: string | null;
  careEn: string | null;
  careVi: string | null;
  heightCm: number | null;
  weightGrams: number | null;
  productType: string;
  isHighlight: boolean;
  modelId: string | null;
  modelUrl: string | null;
  modelName: string | null;
  outfitEn: OutfitItem[];
  outfitVi: OutfitItem[];
  accessories: LocalizedText[];
  images: DollImage[];
};

/**
 * Trả bản ngôn ngữ hiện tại, fallback sang bản còn lại nếu thiếu. Hỗ trợ cả `string | null | undefined`.
 * - Nếu `lang === 'vi'` và có bản VI → trả VI; ngược lại thử EN; cuối cùng trả empty string.
 */
export function pickLang(en: string | null | undefined, vi: string | null | undefined, lang: 'en' | 'vi'): string {
  if (lang === 'vi') {
    return (vi && vi.trim()) || (en && en.trim()) || '';
  }
  return (en && en.trim()) || (vi && vi.trim()) || '';
}