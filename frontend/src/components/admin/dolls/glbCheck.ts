/** V09: kiểm file model phía trình duyệt trước khi xin URL upload (server vẫn kiểm lại ở confirm-upload). */

export const MAX_MODEL_BYTES = 50 * 1024 * 1024;

export type GlbCheckResult = { ok: true } | { ok: false; error: string };

/** Đuôi .glb, ≤ 50 MB, 12 byte đầu: "glTF" + uint32 little-endian version = 2. */
export async function checkGlbFile(file: File): Promise<GlbCheckResult> {
  if (!file.name.toLowerCase().endsWith('.glb')) {
    return { ok: false, error: 'Chỉ nhận file .glb (glTF nhị phân).' };
  }
  if (file.size <= 0) {
    return { ok: false, error: 'File rỗng.' };
  }
  if (file.size > MAX_MODEL_BYTES) {
    return { ok: false, error: 'File vượt quá 50 MB.' };
  }

  const head = new Uint8Array(await readHead(file, 12));
  if (head.length < 12) {
    return { ok: false, error: 'File không phải model .glb hợp lệ.' };
  }
  const magic = String.fromCharCode(head[0], head[1], head[2], head[3]);
  const version = new DataView(head.buffer, head.byteOffset, head.byteLength).getUint32(4, true);
  if (magic !== 'glTF' || version !== 2) {
    return { ok: false, error: 'File không phải model .glb hợp lệ (cần glTF 2.0).' };
  }
  return { ok: true };
}

function readHead(file: File, length: number): Promise<ArrayBuffer> {
  const blob = file.slice(0, length);
  if (typeof blob.arrayBuffer === 'function') return blob.arrayBuffer();
  // jsdom cũ không có Blob.arrayBuffer — dùng FileReader.
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(reader.result as ArrayBuffer);
    reader.onerror = () => reject(reader.error);
    reader.readAsArrayBuffer(blob);
  });
}
