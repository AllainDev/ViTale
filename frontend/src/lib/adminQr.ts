/** V28: types cho /admin/qr (mirror backend DTOs). */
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
}

export interface QrTokenListDto {
  items: QrTokenSummaryDto[];
  total: number;
  page: number;
  pageSize: number;
}

export interface QrTokenEventDto {
  id: string;
  kind: string;
  staffName?: string | null;
  note?: string | null;
  createdAt: string;
}

export interface QrTokenDetailDto {
  summary: QrTokenSummaryDto;
  events: QrTokenEventDto[];
}

export interface QrBulkResultDto {
  total: number;
  succeeded: number;
  skipped: number;
  skippedReasons: { tokenId: string; reason: string }[];
}

import { request } from './api';
import { adminFetch } from './adminApi';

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

export const adminQrApi = {
  listBatches: async (productId?: string) => {
    const qs = productId ? `?productId=${productId}` : '';
    return request<QrBatchListDto>(`/admin/qr/batches${qs}`);
  },
  listTokens: async (filters: { productId?: string; batchId?: string; status?: string; search?: string; ownerEmail?: string; printed?: boolean } = {}) => {
    const qs = new URLSearchParams();
    Object.entries(filters).forEach(([k, v]) => v !== undefined && v !== '' && qs.set(k, String(v)));
    return request<QrTokenListDto>(`/admin/qr/tokens${qs.toString() ? '?' + qs : ''}`);
  },
  getToken: (tokenId: string) => request<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}`),
  updateToken: (tokenId: string, body: { note?: string | null; expiresAt?: string | null }) =>
    request<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}`, { method: 'PATCH', body: JSON.stringify(body) }),
  revokeToken: (tokenId: string, reason: string) =>
    request<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}/revoke`, { method: 'POST', body: JSON.stringify({ reason }) }),
  restoreToken: (tokenId: string) =>
    request<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}/restore`, { method: 'POST' }),
  deleteToken: (tokenId: string) =>
    request<void>(`/admin/qr/tokens/${tokenId}`, { method: 'DELETE' }),
  bulkRevoke: (tokenIds: string[], reason: string) =>
    request<QrBulkResultDto>(`/admin/qr/tokens/bulk-revoke`, { method: 'POST', body: JSON.stringify({ tokenIds, reason }) }),
  bulkPrint: (tokenIds: string[]) =>
    request<QrBulkResultDto>(`/admin/qr/tokens/bulk-print`, { method: 'POST', body: JSON.stringify({ tokenIds }) }),
  transferToken: (tokenId: string, email: string, reason: string) =>
    request<QrTokenDetailDto>(`/admin/qr/tokens/${tokenId}/transfer`, {
      method: 'POST', body: JSON.stringify({ email, reason }),
    }),
  createBatch: (productId: string, count: number, label?: string, note?: string) =>
    request<QrBatchSummaryDto>(`/admin/qr/batches`, { method: 'POST', body: JSON.stringify({ productId, count, label, note }) }),
  importPreview: (productId: string, file: File) => {
    const form = new FormData();
    form.append('productId', productId);
    form.append('file', file);
    return adminFetch<QrImportPreviewDto>('/admin/qr/import/preview', { method: 'POST', body: form });
  },
  importCommit: (previewId: string, batchLabel: string, note?: string) =>
    adminFetch<QrImportCommitResultDto>('/admin/qr/import/commit', { method: 'POST', json: { previewId, batchLabel, note } }),
  exportZip: async (body: { tokenIds?: string[]; batchId?: string; includeRevoked?: boolean }) => {
    const res = await fetch('/api/v1/admin/qr/export', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    });
    if (!res.ok) throw new Error(`Export failed: ${res.status}`);
    const blob = await res.blob();
    return blob;
  },
};