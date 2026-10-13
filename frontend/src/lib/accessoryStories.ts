/**
 * V-32.9e — Tap-on-3D-Accessory auto-story prompt templates.
 *
 * Avatar Nàng Tấm (`nangtam.glb`) mặc `nón ba tầm` (3-layer conical hat,
 * vàng nhạt) + `áo tứ thân` (4-panel traditional dress Bắc Bộ, pink +
 * yellow chest flap) — KHÔNG phải nón lá thường / áo dài Lemur 1934 /
 * ruột tượng dây đeo eo như V-32.7/V-32.9 nguyên thuỷ đã giả định.
 * Hot-zone `dayDeoEo` đã XOÁ (model không có dây đeo eo).
 *
 * <para>Mỗi key map với 1 accessory trên model + cặp prompt VI/EN ngắn gọn
 * mà chatbot dùng để retrieve KB entry tương ứng qua OR-mode stop-word strip
 * (V-32.8b). Khi user chạm vào hot-zone trên model, ChatContext.askAboutAccessory
 * pick prompt tương ứng với `language` hiện tại và feed vào `sendMessage`
 * (đã có ở V-12+, đã tích hợp displayText ở V-32.9d).</para>
 *
 * <para>Thêm accessory mới:
 * <list type="number">
 *   <item>Insert KB entry mới (vi+en) với topic name unique — match với prompt.</item>
 *   <item>Thêm key vào <see cref="ACCESSORY_STORIES"/> dưới đây.</item>
 *   <item>Thêm <c>top%/left%</c> anchor trong <c>ACCESSORY_ZONES</c>.</item>
 *   <item>Test prompt pulls correct row from KB.</item>
 * </list></para>
 */

export type AccessoryKey = 'nonBaTam' | 'aoTuThan';

/** Prompt tự nhiên cho mỗi accessory, song ngữ vi/en. */
export const ACCESSORY_STORIES: Record<AccessoryKey, { vi: string; en: string }> = {
  nonBaTam: {
    vi: 'Kể về chiếc nón ba tầm truyền thống của phụ nữ Bắc Bộ và vì sao nó đi cùng tứ thân trong đời sống phố cổ Hà Nội.',
    en: 'Tell me about the Vietnamese nón ba tầm (three-tier conical hat) of Bắc Bộ women and its place beside the áo tứ thân in Hà Nội old-quarter life.',
  },
  aoTuThan: {
    vi: 'Kể về chiếc áo tứ thân — bốn thân vải buộc ngang eo không tay áo — và vai trò của nó trong tà áo Bắc Bộ trước khi áo dài Lemur ra đời 1934.',
    en: 'Tell me about the áo tứ thân — the four-panel traditional dress tied at the waist without sleeves — and its place in Bắc Bộ dress before Lemur\'s áo dài (1934).',
  },
} as const;

/** Display name cho tooltip / aria-label. */
export const ACCESSORY_DISPLAY: Record<AccessoryKey, { vi: string; en: string }> = {
  nonBaTam:  { vi: 'Nón ba tầm', en: 'Three-tier hat' },
  aoTuThan:  { vi: 'Áo tứ thân', en: 'Four-panel dress' },
} as const;

/** Vị trí zone trên canvas (relative %-based, không phụ thuộc mesh names). */
export interface AccessoryZoneLayout {
  /** top % from canvas top. 0 = đỉnh, 100 = đáy. */
  topPct: number;
  /** left % from canvas left. 50 = giữa theo chiều ngang. */
  leftPct: number;
  /** Đường kính zone (px). */
  sizePx: number;
}

export const ACCESSORY_ZONES: Record<AccessoryKey, AccessoryZoneLayout> = {
  // V-32.9e: zones được re-tune dựa trên screenshot thực tế model Nàng Tấm
  // đội nón ba tầm + mặc áo tứ thân. Iterate nếu user feedback tiếp.
  nonBaTam: { topPct: 22, leftPct: 50, sizePx: 90 },  // đỉnh nón ba tầm
  aoTuThan: { topPct: 43, leftPct: 50, sizePx: 80 },  // cổ áo — trên mép khung chat (CompanionPanel: top-[50%])
} as const;

export const ALL_ACCESSORY_KEYS: readonly AccessoryKey[] = ['nonBaTam', 'aoTuThan'] as const;

/**
 * Trả prompt theo ngôn ngữ user đang dùng. Mặc định 'vi' khi
 * không nhận diện được (giữ an toàn cho chatbot tiếng Việt).
 */
export function getAccessoryPrompt(key: AccessoryKey, language: 'vi' | 'en' | string): string {
  const story = ACCESSORY_STORIES[key];
  if (!story) {
    throw new Error(`Unknown accessory key: ${key}`);
  }
  return language === 'en' ? story.en : story.vi;
}

/**
 * Trả display name theo ngôn ngữ.
 */
export function getAccessoryDisplay(key: AccessoryKey, language: 'vi' | 'en' | string): string {
  const display = ACCESSORY_DISPLAY[key];
  if (!display) throw new Error(`Unknown accessory key: ${key}`);
  return language === 'en' ? display.en : display.vi;
}
