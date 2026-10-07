import { adminFetch } from './adminApi';

/** V28/V3-02: types cho /admin/qr (mirror backend `Application/DTOs/Admin/QrDtos.cs`). */
export interface QrBatchSummaryDto {
  id: string;
  label: string;
  productId: string;
  productName: string;
  totalCount: number;
  available: number;
  claimed: number;
  revoked: number;
  createdAt: string;
  createdByStaffName: string | null;
  note: string | null;
  lastExportedAt: string | null;
  lastPrintedAt: string | null;
}

export interface QrBatchListDto {
  items: QrBatchSummaryDto[];
  total: number;
  page: number;
  pageSize: number;
}

export interface QrTokenSummaryDto {
  id: string;
  tokenLast6: string;
  productId: string;
  productName: string;
  batchId: string | null;
  batchLabel: string | null;
  status: string;
  isPrinted: boolean;
  isExported: boolean;
  ownerEmailMasked: string | null;
  generatedAt: string;
  expiresAt: string | null;
  claimedByTravelerId: string | null;
  /** V3-02: mã đầy đủ + link quét + email đầy đủ (E8) + lúc kích hoạt. */
  token: string;
  qrUrl: string;
  ownerEmail: string | null;
  claimedAt: string | null;
}

export interface QrStatusCounts {
  total: number;
  available: number;
  claimed: number;
  revoked: number;
  expired: number;
}

export interface QrTokenListDto {
  items: QrTokenSummaryDto[];
  total: number;
  page: number;
  pageSize: number;
  counts: QrStatusCounts;
}

export interface QrTokenEventDto {
  id: string;
  kind: string;
  actorName?: string | null;
  note?: string | null;
  createdAt: string;
}

/** Backend trả `{ token: <summary>, events }`. */
export interface QrTokenDetailDto {
  token: QrTokenSummaryDto;
  events: QrTokenEventDto[];
}

export interface QrBulkResultDto {
  totalRequested: number;
  succeeded: number;
  skipped: number;
  skippedList: { tokenId: string; reason: string }[];
}

/** V3-01: nhập mã đã in — kết quả xem trước (01-CONTRACTS v3). Không bao giờ chứa mã đầy đủ. */
export type QrImportResult =
  | 'new' | 'attach' | 'existsSameBatch' | 'conflict' | 'invalidFormat' | 'invalidSignature' | 'duplicateInFile';

export interface QrImportPreviewDto {
  previewId: string;
  expiresAt: string;
  productId: string;
  productName: string;
  counts: Record<QrImportResult, number>;
  rows: { line: number; last6: string; result: QrImportResult }[];
  warnings: string[];
}

export interface QrImportCommitResultDto {
  batchId: string;
  created: number;
  attached: number;
  skipped: number;
}

export interface QrTokenFilters {
  productId?: string;
  batchId?: string;
  status?: string;
  search?: string;
  ownerEmail?: string;
  printed?: boolean;
  page?: number;
  pageSize?: number;
}

function query(params: Record<string, string | number | boolean | undefined>): string {
  const qs = new URLSearchParams();
  Object.entries(params).forEach(([k, v]) => { if (v !== undefined && v !== '') qs.set(k, String(v)); });
  const s = qs.toString();
  return s ? `?${s}` : '';
}

// V3-02 (FINDINGS V3-015): mọi lời gọi đi qua adminFetch ⇒ có header X-ViTale-Staff + lỗi là AdminApiError.
export const adminQrApi = {
  listBatches: (productId?: string, page?: number, pageSize?: number) =>
    adminFetch<QrBatchListDto>(`/admin/qr/batches${query({ productId, page, pageSize })}`),
  listTokens: (filters: QrTokenFilters = {}) =>
    adminFetch<QrTokenListDto>(`/admin/qr/tokens${query({ ...filters })}`),
  getToken: (tokenId: string) => adminFetch<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}`),
  updateToken: (tokenId: string, body: { note?: string | null; expiresAt?: string | null }) =>
    adminFetch<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}`, { method: 'PATCH', json: body }),
  revokeToken: (tokenId: string, reason: string) =>
    adminFetch<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}/revoke`, { method: 'POST', json: { reason } }),
  restoreToken: (tokenId: string) =>
    adminFetch<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}/restore`, { method: 'POST' }),
  deleteToken: (tokenId: string) =>
    adminFetch<void>(`/admin/qr/tokens/${tokenId}`, { method: 'DELETE' }),
  bulkRevoke: (tokenIds: string[], reason: string) =>
    adminFetch<QrBulkResultDto>(`/admin/qr/tokens/bulk-revoke`, { method: 'POST', json: { tokenIds, reason } }),
  bulkPrint: (tokenIds: string[]) =>
    adminFetch<QrBulkResultDto>(`/admin/qr/tokens/bulk-print`, { method: 'POST', json: { tokenIds } }),
  transferToken: (tokenId: string, email: string, reason: string) =>
    adminFetch<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}/transfer`, { method: 'POST', json: { email, reason } }),
  createBatch: (productId: string, count: number, label?: string, note?: string) =>
    adminFetch<QrBatchSummaryDto>(`/admin/qr/batches`, { method: 'POST', json: { productId, count, label, note } }),
  importPreview: (productId: string, file: File) => {
    const form = new FormData();
    form.append('productId', productId);
    form.append('file', file);
    return adminFetch<QrImportPreviewDto>('/admin/qr/import/preview', { method: 'POST', body: form });
  },
  importCommit: (previewId: string, batchLabel: string, note?: string) =>
    adminFetch<QrImportCommitResultDto>('/admin/qr/import/commit', { method: 'POST', json: { previewId, batchLabel, note } }),
  /** V3-02 (FINDINGS V3-003): URL tuyệt đối qua API_BASE_URL, không còn fetch tương đối vào Pages. */
  exportZip: async (body: { tokenIds?: string[]; batchId?: string; includeRevoked?: boolean }) => {
    const res = await adminFetch<Response>('/admin/qr/export', { method: 'POST', json: body, raw: true });
    return res.blob();
  },
};
