/**
 * V4-07: cắt câu trả lời thành đoạn đọc TTS. KHÔNG import gì — script `scripts/gen-static-tts.ts` (Node) dùng chung
 * để tên đoạn trong bảng MP3 tĩnh khớp đúng đoạn trình duyệt gửi, bất kể chữ về nhanh hay chậm.
 */

/**
 * Phần để đọc to: bỏ các dòng server gắn cuối câu trả lời — "📍 Bản đồ: …" (link quán) và "🍽 …" (ảnh món, tác giả, giấy phép).
 * Phải bỏ TRƯỚC khi cắt đoạn: cắt ở "Ảnh: " thì nửa sau dòng mất ký hiệu, server không còn nhận ra để lọc.
 */
export function speakablePart(text: string): string {
  const i = text.search(/\n\s*(?:📍|🍽)/u);
  return i < 0 ? text : text.slice(0, i);
}

/** Đoạn ngắn hơn mức này thì gom với câu sau (tránh gọi TTS cho "1." hay "Ừ."). */
export const MIN_CHUNK = 40;
/** Ranh giới câu: dấu kết câu + khoảng trắng, hoặc xuống dòng. */
export const BOUNDARY = /[.!?…:;](?=\s)|\n/g;

/** Phần câu đã trọn trong `rest` (độ dài cắt), hoặc 0 nếu chưa đủ. `done` chỉ quyết định phần đuôi không có ranh giới. */
export function sentenceCut(rest: string, done: boolean): number {
  let cut = 0;
  for (const m of rest.matchAll(BOUNDARY)) {
    const end = m.index! + m[0].length;
    if (end >= MIN_CHUNK) { cut = end; break; }
  }
  return cut || (done ? rest.length : 0);
}

/** Các đoạn (đã trim, bỏ rỗng) mà `feedSpeech` gửi TTS cho trọn văn bản. */
export function speechChunks(fullText: string): string[] {
  const out: string[] = [];
  let rest = fullText;
  while (rest.length > 0) {
    const cut = sentenceCut(rest, true);
    const chunk = rest.slice(0, cut).trim();
    if (chunk) out.push(chunk);
    rest = rest.slice(cut);
  }
  return out;
}
