import { adminFetch } from './adminApi';
import type { PlaceType } from './destinationsApi';

// V3-10/V3-18 — kiểu + hàm API admin cho nội dung điểm đến.

export const DEFAULT_RADIUS: Record<PlaceType, number> = { spot: 150, complex: 400, town: 1500, vast: 3000 };
export const RADIUS_MIN = 50;
export const RADIUS_MAX = 5000;

export interface CheckpointContentPatch {
  name?: string;
  latitude?: number;
  longitude?: number;
  isActive?: boolean;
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


export interface AdminCheckpointImage {
  id: string; sortOrder: number; width: number; height: number;
  altEn: string | null; altVi: string | null; credit: string; license: string; sourceUrl: string | null;
  url: string; thumbUrl: string | null;
}

/** GET /admin/checkpoints/{id} — V3-18 */
export interface AdminCheckpointDetail {
  id: string; name: string; nameVi: string | null; regionId: string | null; regionName: string;
  provinceCode: string | null; latitude: number; longitude: number; radius: number; isActive: boolean;
  placeType: PlaceType; summaryEn: string | null; summaryVi: string | null; storyEn: string | null; storyVi: string | null;
  sources: string | null; sortOrder: number; isPublished: boolean; slug: string | null;
  images: AdminCheckpointImage[];
}

/** Một dòng của GET /admin/checkpoints. */
export interface AdminCheckpointRow {
  id: string; name: string; nameVi: string | null; regionId: string | null; regionName: string;
  provinceCode: string | null; latitude: number; longitude: number; radius: number; isActive: boolean;
  placeType: PlaceType; summaryEn: string | null; summaryVi: string | null; storyEn: string | null; storyVi: string | null;
  sortOrder: number; isPublished: boolean; slug: string | null; imageCount: number;
}

export interface ImportResult { created: string[]; skipped: string[]; errors: { slug: string; message: string }[] }

export const adminCheckpoints = {
  list: (params: URLSearchParams) =>
    adminFetch<{ checkpoints: AdminCheckpointRow[]; total: number }>(`/admin/checkpoints?${params}`),
  get: (id: string) => adminFetch<AdminCheckpointDetail>(`/admin/checkpoints/${id}`),
  create: (body: CheckpointContentPatch & { name: string; latitude: number; longitude: number; region: string }) =>
    adminFetch<{ id: string }>('/admin/checkpoints', { method: 'POST', json: body }),
  remove: (id: string) => adminFetch(`/admin/checkpoints/${id}`, { method: 'DELETE' }),
  /** V3-11: nhập file JSON trong content/destinations (idempotent theo slug, chưa công khai). */
  importJson: (items: unknown[]) => adminFetch<ImportResult>('/admin/checkpoints/import', { method: 'POST', json: items }),
  /** Công khai mọi điểm nháp đã đủ tỉnh + câu chuyện EN/VI + ảnh. */
  publishReady: () => adminFetch<{ published: number; skipped: number }>('/admin/checkpoints/publish-ready', { method: 'POST' }),
  syncProvinces: () => adminFetch<{ provinces: number; created: number }>('/admin/regions/sync-provinces', { method: 'POST' }),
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
