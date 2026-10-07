import { adminFetch } from './adminApi';

// V09 — kiểu dữ liệu + hàm gọi API admin búp bê / model 3D / mã QR (01-CONTRACTS C.3).

export type TokenStatus = 'Available' | 'Claimed' | 'Revoked' | 'Expired';

export interface DollTokenCounts { available: number; claimed: number; revoked: number; expired: number }

export interface DollModelRef { id: string; name: string; hasFile: boolean }

export interface DollAdminSummary {
  productId: string;
  name: string;
  nameVi: string | null;
  slug: string | null;
  coverImageUrl: string | null;
  isDeleted: boolean;
  model: DollModelRef | null;
  tokens: DollTokenCounts;
}

export interface LinkedDollRef { productId: string; name: string }

export interface ModelDto {
  id: string;
  name: string;
  description: string | null;
  regionId: string | null;
  modelUrl: string | null;
  hasFile: boolean;
  modelSizeBytes: number | null;
  modelUploadedAt: string | null;
  modelScale: number;
  modelPositionY: number;
  linkedDoll: LinkedDollRef | null;
  updatedAt: string;
}

export interface DollAdminDetail extends Omit<DollAdminSummary, 'model'> { model: ModelDto | null }

export interface TokenDto {
  id: string;
  token: string;
  qrUrl: string;
  status: TokenStatus;
  batchLabel: string | null;
  generatedAt: string;
  expiresAt: string | null;
  claimedAt: string | null;
  ownerEmailMasked: string | null;
  revokedAt: string | null;
  revokeReason: string | null;
}

export interface TokenPage { items: TokenDto[]; total: number; page: number; pageSize: number; batches: string[] }

export interface TokenQuery {
  status?: 'available' | 'claimed' | 'revoked' | 'expired';
  batch?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}

export interface ModelPage { items: ModelDto[]; total: number; page: number; pageSize: number }

export interface ModelInput { name: string; description?: string | null; regionId?: string | null }

export interface ModelUpdateInput extends ModelInput { modelScale: number; modelPositionY: number }

export interface ModelUploadUrl { uploadUrl: string; key: string; contentType: string; expiresAt: string }

function qs(params: Record<string, string | number | undefined>): string {
  const q = new URLSearchParams();
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== '') q.set(k, String(v));
  }
  const s = q.toString();
  return s ? `?${s}` : '';
}

// ── Búp bê ────────────────────────────────────────────────────────────────

export const listDolls = () => adminFetch<DollAdminSummary[]>('/admin/dolls');

export const getDoll = (id: string) => adminFetch<DollAdminDetail>(`/admin/dolls/${id}`);

export const linkModel = (productId: string, modelId: string | null) =>
  adminFetch<DollAdminSummary>(`/admin/dolls/${productId}/model`, { method: 'PUT', json: { modelId } });

// ── Mã QR ─────────────────────────────────────────────────────────────────

export const listTokens = (productId: string, q: TokenQuery = {}) =>
  adminFetch<TokenPage>(`/admin/dolls/${productId}/tokens${qs({ ...q })}`);

export const generateTokens = (productId: string, count: number, batchLabel?: string) =>
  adminFetch<{ batchLabel: string; tokens: TokenDto[] }>(`/admin/dolls/${productId}/tokens`, {
    method: 'POST',
    json: { count, batchLabel: batchLabel?.trim() || null },
  });

export const revokeToken = (productId: string, tokenId: string, reason: string) =>
  adminFetch<TokenDto>(`/admin/dolls/${productId}/tokens/${tokenId}/revoke`, { method: 'POST', json: { reason } });

export async function exportTokensCsv(productId: string, batch?: string): Promise<Blob> {
  const res = await adminFetch<Response>(`/admin/dolls/${productId}/tokens/export.csv${qs({ batch })}`, { raw: true });
  return res.blob();
}

// ── Model 3D ──────────────────────────────────────────────────────────────

export const listModels = (q: { search?: string; page?: number; pageSize?: number } = {}) =>
  adminFetch<ModelPage>(`/admin/models${qs({ ...q })}`);

export const getModel = (id: string) => adminFetch<ModelDto>(`/admin/models/${id}`);

export const createModel = (input: ModelInput) =>
  adminFetch<ModelDto>('/admin/models', { method: 'POST', json: input });

export const updateModel = (id: string, input: ModelUpdateInput) =>
  adminFetch<ModelDto>(`/admin/models/${id}`, { method: 'PUT', json: input });

export const deleteModel = (id: string) => adminFetch<void>(`/admin/models/${id}`, { method: 'DELETE' });

export const requestModelUpload = (id: string, fileName: string, sizeBytes: number) =>
  adminFetch<ModelUploadUrl>(`/admin/models/${id}/upload-url`, { method: 'POST', json: { fileName, sizeBytes } });

export const confirmModelUpload = (id: string, key: string) =>
  adminFetch<ModelDto>(`/admin/models/${id}/confirm-upload`, { method: 'POST', json: { key } });

// ── Vùng (dropdown) ───────────────────────────────────────────────────────

export interface RegionOption { id: string; name: string; slug: string }

export const listRegionOptions = async () =>
  (await adminFetch<{ regions: RegionOption[] }>('/admin/regions/options')).regions ?? [];

/** Dung lượng file dạng "12.3 MB". */
export function formatMb(bytes: number | null | undefined): string {
  if (!bytes) return '—';
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export function formatDateTime(iso: string | null | undefined): string {
  if (!iso) return '—';
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? '—' : d.toLocaleString('vi-VN', { hour12: false });
}
