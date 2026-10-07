import { adminFetch } from './adminApi';
import type { PlaceType } from './destinationsApi';

// V3-10 — kiểu + hàm API admin cho nội dung điểm đến. UI dùng ở V3-18.

export const DEFAULT_RADIUS: Record<PlaceType, number> = { spot: 150, complex: 400, town: 1500, vast: 3000 };
export const RADIUS_MIN = 50;
export const RADIUS_MAX = 5000;

export interface CheckpointContentPatch {
  name?: string;
  nameVi?: string;
  regionId?: string;
  radius?: number;
  placeType?: PlaceType;
  summaryEn?: string;
  summaryVi?: string;
  storyEn?: string;
  storyVi?: string;
  /** Mỗi dòng 1 URL. */
  sources?: string;
  sortOrder?: number;
  /** true ⇒ backend kiểm đủ tỉnh + câu chuyện EN/VI + ≥ 1 ảnh, thiếu ⇒ DESTINATION_INCOMPLETE. */
  isPublished?: boolean;
}

export interface AddImageInput {
  key: string;
  thumbKey?: string | null;
  width: number;
  height: number;
  credit: string;
  license: string;
  altEn?: string | null;
  altVi?: string | null;
  sourceUrl?: string | null;
}

export interface UploadUrl { uploadUrl: string; key: string; contentType: string; expiresAt: string }

export const adminCheckpoints = {
  patch: (id: string, body: CheckpointContentPatch) =>
    adminFetch(`/admin/checkpoints/${id}`, { method: 'PATCH', json: body }),
  reorder: (items: { id: string; sortOrder: number }[]) =>
    adminFetch('/admin/checkpoints/reorder', { method: 'PATCH', json: items }),
  imageUploadUrl: (id: string, contentType: string, sizeBytes: number) =>
    adminFetch<UploadUrl>(`/admin/checkpoints/${id}/images/upload-url`, { method: 'POST', json: { contentType, sizeBytes } }),
  addImage: (id: string, body: AddImageInput) =>
    adminFetch(`/admin/checkpoints/${id}/images`, { method: 'POST', json: body }),
  deleteImage: (id: string, imageId: string) =>
    adminFetch(`/admin/checkpoints/${id}/images/${imageId}`, { method: 'DELETE' }),
  reorderImages: (id: string, items: { id: string; sortOrder: number }[]) =>
    adminFetch(`/admin/checkpoints/${id}/images/reorder`, { method: 'PATCH', json: items }),
};
