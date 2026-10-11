import { Html5Qrcode } from 'html5-qrcode';

export interface PickedCodes {
  /** File gửi lên API xem trước (CSV gốc, hoặc CSV dựng từ ảnh QR). */
  file: File;
  /** Ảnh không đọc được mã (tên file). */
  failed: string[];
  /** Số ảnh đã đọc được mã (0 nếu là CSV). */
  decoded: number;
}

const isCsv = (f: File) => /\.csv$/i.test(f.name) || f.type === 'text/csv';
const isImage = (f: File) => /^image\/(png|jpe?g|webp)$/.test(f.type) || /\.(png|jpe?g|webp)$/i.test(f.name);

/**
 * Nhận file thả vào: 1 file CSV ⇒ dùng luôn; nhiều ảnh QR ⇒ đọc mã từng ảnh ngay trên trình duyệt
 * rồi dựng CSV cột `url_trong_qr` (API xem trước hiểu sẵn). `hostId` = id 1 div ẩn cho html5-qrcode.
 */
export async function pickCodes(files: File[], hostId: string): Promise<PickedCodes | null> {
  const csv = files.find(isCsv);
  if (csv) return { file: csv, failed: [], decoded: 0 };
  const images = files.filter(isImage).sort((a, b) => a.name.localeCompare(b.name, undefined, { numeric: true }));
  if (images.length === 0) return null;

  const reader = new Html5Qrcode(hostId, { verbose: false });
  const urls: string[] = [];
  const failed: string[] = [];
  for (const img of images) {
    try {
      urls.push((await reader.scanFile(img, false)).trim());
    } catch {
      failed.push(img.name);
    }
  }
  try { reader.clear(); } catch { /* đã dọn */ }
  const body = ['url_trong_qr', ...urls.map((u) => `"${u.replace(/"/g, '""')}"`)].join('\n');
  return { file: new File([body], `anh-qr-${urls.length}.csv`, { type: 'text/csv' }), failed, decoded: urls.length };
}
