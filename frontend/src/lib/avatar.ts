import { API_BASE_URL } from './apiBase';

const SIZE = 256;

/** Cắt vuông ở giữa + thu về 256×256 ngay trên trình duyệt (WebP nếu hỗ trợ, không thì JPEG). */
export async function cropAvatar(file: File): Promise<Blob> {
  const bmp = await createImageBitmap(file);
  const side = Math.min(bmp.width, bmp.height);
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = SIZE;
  canvas.getContext('2d')!.drawImage(bmp, (bmp.width - side) / 2, (bmp.height - side) / 2, side, side, 0, 0, SIZE, SIZE);
  bmp.close();
  const toBlob = (type: string) => new Promise<Blob | null>((r) => canvas.toBlob(r, type, 0.85));
  const webp = await toBlob('image/webp');
  // Safari cũ không mã hoá được WebP ⇒ trả PNG; khi đó dùng JPEG cho nhẹ.
  const blob = webp?.type === 'image/webp' ? webp : await toBlob('image/jpeg');
  if (!blob) throw new Error('crop failed');
  return blob;
}

export const avatarApi = {
  async upload(file: File): Promise<void> {
    const blob = await cropAvatar(file);
    const form = new FormData();
    form.append('file', blob, blob.type === 'image/webp' ? 'avatar.webp' : 'avatar.jpg');
    const res = await fetch(`${API_BASE_URL}/me/avatar`, { method: 'POST', body: form, credentials: 'include' });
    if (!res.ok) throw new Error(`avatar ${res.status}`);
  },
  async remove(): Promise<void> {
    const res = await fetch(`${API_BASE_URL}/me/avatar`, { method: 'DELETE', credentials: 'include' });
    if (!res.ok) throw new Error(`avatar ${res.status}`);
  },
};
