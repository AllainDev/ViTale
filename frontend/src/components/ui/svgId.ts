/** useId() của React có thể chứa ":" hoặc "«»" — không hợp lệ trong url(#id). */
export function toSvgId(reactId: string, prefix: string): string {
  return `${prefix}-${reactId.replace(/[^a-zA-Z0-9_-]/g, '')}`;
}

/** Hash chuỗi ổn định (FNV-1a) — cùng input cho cùng output ở server lẫn client (không lệch hydration). */
export function stableHash(input: string): number {
  let h = 0x811c9dc5;
  for (let i = 0; i < input.length; i++) {
    h ^= input.charCodeAt(i);
    h = Math.imul(h, 0x01000193);
  }
  return h >>> 0;
}
