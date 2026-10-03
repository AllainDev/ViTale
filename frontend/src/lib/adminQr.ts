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

import { request } from './api';

export const adminQrApi = {
  listBatches: async (productId?: string) => {
    const qs = productId ? `?productId=${productId}` : '';
    return request<QrBatchListDto>(`/admin/qr/batches${qs}`);
  },
  listTokens: async (filters: { productId?: string; batchId?: string; status?: string; search?: string } = {}) => {
    const qs = new URLSearchParams();
    Object.entries(filters).forEach(([k, v]) => v && qs.set(k, v));
    return request<QrTokenListDto>(`/admin/qr/tokens${qs.toString() ? '?' + qs : ''}`);
  },
};