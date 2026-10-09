/**
 * V-32.9 — Tap-on-3D-Accessory auto-story prompt templates.
 *
 * Each key maps to a bẹc phụ kiện (accessory) búp bê + cặp prompt VI/EN ngắn gọn
 * mà chatbot dùng để retrieve KB entry tương ứng qua OR-mode stop-word strip
 * (V-32.8b). Khi user chạm vào hot-zone trên model, ChatContext.askAboutAccessory
 * pick prompt tương ứng với `language` hiện tại và feed vào `sendMessage`
 * (đã có ở V-12+).
 *
 * <para>KHÔNG hard-code "VI only" hay "EN only" — cả hai đều kích hoạt. Prompt
 * viết tự nhiên, không phải lệnh ("Kể về..." chứ không phải "Hãy cho biết...").</para>
 *
 * <para>Thêm accessory mới:
 * <list type="number">
 *   <item>Insert KB entry mới (vi+en) với topic name unique — match với prompt.</item>
 *   <item>Thêm key vào <see cref="ACCESSORY_STORIES"/> dưới đây.</item>
 *   <item>Thêm <c>top%/left%</c> anchor trong <c>ACCESSORY_ZONES</c>.</item>
 *   <item>Test prompt pulls correct row from KB.</item>
 * </list></para>
 */

export type AccessoryKey = 'hat' | 'ao' | 'dayDeoEo';

/** Prompt tự nhiên cho mỗi accessory, song ngữ vi/en. */
export const ACCESSORY_STORIES: Record<AccessoryKey, { vi: string; en: string }> = {
  hat: {
    vi: 'Kể về chiếc nón lá truyền thống Việt Nam và vì sao nó gắn bó với đời sống phố cổ Hà Nội.',
    en: 'Tell me about the traditional Vietnamese conical hat (nón lá) and why it is tied to life in the Hanoi Old Quarter.',
  },
  ao: {
    vi: 'Kể về áo dài Lemur Cát Tường 1934 và vị trí của nó trong lịch sử thời trang Hà Nội.',
    en: 'Tell me about the Lemur Cát Tường áo dài (1934) and its place in the history of Hanoi fashion.',
  },
  dayDeoEo: {
    vi: 'Giải thích cho mình về ruột tượng — dây đeo eo truyền thống của phụ nữ Hà Nội xưa.',
    en: 'Tell me about the ruột tượng — the traditional waist-sash of old Hà Nội women.',
  },
} as const;

/** Display name cho tooltip / aria-label. */
export const ACCESSORY_DISPLAY: Record<AccessoryKey, { vi: string; en: string }> = {
  hat: { vi: 'Nón lá', en: 'Conical hat' },
  ao: { vi: 'Áo dài', en: 'Áo dài' },
  dayDeoEo: { vi: 'Dây đeo eo', en: 'Waist sash' },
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
  // V-32.9d: reposition để zone rơi đúng accessory thực tế trên model.
  // Hình Nàng Tấm có các phụ kiện ở: nón lá (đỉnh đầu), áo dài (thân trên),
  // dây đeo eo (nơ thắt eo). Vị trí % là top-relative của fullscreen avatar stage.
  hat:      { topPct: 18, leftPct: 50, sizePx: 84 }, // trên đỉnh nón lá
  ao:       { topPct: 52, leftPct: 50, sizePx: 96 }, // ngực / thân áo
  dayDeoEo: { topPct: 66, leftPct: 50, sizePx: 84 }, // nơ thắt eo
} as const;

export const ALL_ACCESSORY_KEYS: readonly AccessoryKey[] = ['hat', 'ao', 'dayDeoEo'] as const;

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
