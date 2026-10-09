// P04 — Dữ liệu tĩnh cho Nàng Tấm (dùng khi API lỗi mạng / 5xx; 404 vẫn trả null).
// Nội dung khớp với P02 seed (xem backend/Infrastructure/Persistence/DatabaseSeeder.cs).

import type { DollDetail, DollImage, DollSummary } from './types';
import { DEFAULT_MODEL_URL } from '../../lib/defaultModel';

const IMG = '/images/dolls/nang-tam';

const NANG_TAM_IMAGES: DollImage[] = [
  {
    url: `${IMG}/nang-tam-trong-hop.webp`,
    altEn: 'Nàng Tấm doll in her quai thao hat, standing in her windowed ViTale gift box decorated with lotus flowers and the Turtle Tower',
    altVi: 'Búp bê Nàng Tấm đội nón quai thao, đứng trong hộp quà ViTale có cửa sổ, trang trí hoa sen và Tháp Rùa',
    captionEn: 'In her gift box',
    captionVi: 'Trong hộp quà',
  },
  {
    url: `${IMG}/nang-tam-non-quai-thao.webp`,
    altEn: 'Nàng Tấm doll wearing a flat quai thao hat, holding a pink lotus',
    altVi: 'Búp bê Nàng Tấm đội nón quai thao, tay cầm hoa sen hồng',
    captionEn: 'With her quai thao hat',
    captionVi: 'Với nón quai thao',
  },
  {
    url: `${IMG}/nang-tam-non-la.webp`,
    altEn: 'Nàng Tấm wearing a conical nón lá',
    altVi: 'Nàng Tấm đội nón lá',
    captionEn: 'With a conical hat',
    captionVi: 'Với nón lá',
  },
  {
    url: `${IMG}/nang-tam-non-quai-thao-hoa-tiet.webp`,
    altEn: 'Quai thao hat stitched with red thread, lotus in full bloom',
    altVi: 'Nón quai thao khâu chỉ đỏ, hoa sen nở',
    captionEn: 'Detail of the hat',
    captionVi: 'Cận cảnh chiếc nón',
  },
  {
    url: `${IMG}/nang-tam-khong-non.webp`,
    altEn: 'Nàng Tấm without her hat, showing her long braid and áo tứ thân',
    altVi: 'Nàng Tấm không đội nón, lộ tóc tết dài và áo tứ thân',
    captionEn: 'Without a hat',
    captionVi: 'Không đội nón',
  },
];

const NANG_TAM_STORY_EN =
  "Born from a fairy tale every Vietnamese child grows up with, Nàng Tấm returns in a new form — modern, graceful and full of spirit. She wears the áo tứ thân and carries a lotus. Scan the QR card in her gift box and she becomes your travel companion: stories of history, places worth the detour, and the food of the S-shaped land.";

const NANG_TAM_STORY_VI =
  'Bước ra từ câu chuyện cổ tích tuổi thơ của mọi người Việt, Nàng Tấm trở lại trong dáng vẻ mới — hiện đại, duyên dáng và đầy sức sống. Nàng mặc áo tứ thân, tay cầm hoa sen. Quét thiệp QR trong hộp quà, nàng thành người bạn đồng hành: kể chuyện lịch sử, gợi ý nơi đáng ghé và những món ngon khắp dải đất hình chữ S.';

export const FALLBACK_NANG_TAM_DETAIL: DollDetail = {
  id: '44444444-0000-0000-0000-000000000001',
  slug: 'nang-tam',
  name: 'Nàng Tấm',
  nameVi: 'Nàng Tấm',
  subtitleEn: 'A travel companion who talks with you · Hand-crocheted in Vietnam',
  subtitleVi: 'Bạn đồng hành biết trò chuyện · Móc tay tại Việt Nam',
  descriptionEn:
    "Born from a fairy tale every Vietnamese child grows up with, Nàng Tấm returns in a new form — modern, graceful and full of spirit. Scan the QR card in her gift box, and she becomes your travel companion.",
  descriptionVi:
    'Bước ra từ câu chuyện cổ tích tuổi thơ của mọi người Việt, Nàng Tấm trở lại trong dáng vẻ mới — hiện đại, duyên dáng và đầy sức sống. Quét thiệp QR trong hộp quà, nàng thành người bạn đồng hành của bạn.',
  storyEn: NANG_TAM_STORY_EN,
  storyVi: NANG_TAM_STORY_VI,
  stampText: 'QUAN HỌ',
  price: null,
  region: 'Hà Nội',
  materialEn: 'Organic yarn',
  materialVi: 'Len hữu cơ',
  careEn: null,
  careVi: null,
  heightCm: null,
  weightGrams: null,
  productType: 'Doll',
  isHighlight: true,
  modelId: '99999999-0000-0000-0000-000000000005',
  modelUrl: DEFAULT_MODEL_URL,
  modelName: 'Nàng Tấm',
  outfitEn: [
    { name: 'Quai thao hat (nón quai thao)', note: null },
    { name: 'Four-panel dress (áo tứ thân)', note: null },
    { name: 'Bodice (yếm)', note: null },
    { name: 'Silk sash', note: null },
    { name: 'Lotus flower', note: null },
  ],
  outfitVi: [
    { name: 'Nón quai thao', note: null },
    { name: 'Áo tứ thân', note: null },
    { name: 'Yếm', note: null },
    { name: 'Thắt lưng lụa', note: null },
    { name: 'Hoa sen', note: null },
  ],
  accessories: [
    { en: 'Nàng Tấm doll', vi: 'Búp bê Nàng Tấm' },
    { en: 'Quai thao hat', vi: 'Nón quai thao' },
    { en: 'Crocheted lotus', vi: 'Hoa sen móc len' },
    { en: 'Nàng Tấm gift box with window', vi: 'Hộp quà Nàng Tấm có cửa sổ' },
  ],
  images: NANG_TAM_IMAGES,
};

export const FALLBACK_NANG_TAM_SUMMARY: DollSummary = {
  id: FALLBACK_NANG_TAM_DETAIL.id,
  slug: FALLBACK_NANG_TAM_DETAIL.slug,
  title: FALLBACK_NANG_TAM_DETAIL.name,
  vietnameseTitle: FALLBACK_NANG_TAM_DETAIL.nameVi ?? FALLBACK_NANG_TAM_DETAIL.name,
  price: FALLBACK_NANG_TAM_DETAIL.price,
  region: FALLBACK_NANG_TAM_DETAIL.region,
  material: FALLBACK_NANG_TAM_DETAIL.materialEn,
  image: NANG_TAM_IMAGES[0]?.url ?? null,
  secondaryImage: NANG_TAM_IMAGES[1]?.url ?? null,
  subtitleEn: FALLBACK_NANG_TAM_DETAIL.subtitleEn,
  subtitleVi: FALLBACK_NANG_TAM_DETAIL.subtitleVi,
  stampText: FALLBACK_NANG_TAM_DETAIL.stampText,
  productType: 'Doll',
  isHighlight: true,
};