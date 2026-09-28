// P04 — Lớp dữ liệu cho màn hình Búp bê (D10).
// fetchDolls / fetchDoll: gọi backend, fallback về dollsFallback khi lỗi mạng / 5xx.
// 404 → trả null (KHÔNG fallback). Hỗ trợ AbortController qua AbortSignal tuỳ chọn.

import { FALLBACK_NANG_TAM_DETAIL, FALLBACK_NANG_TAM_SUMMARY } from './dollsFallback';
import type { DollDetail, DollSummary } from './types';

// Canvas.tsx cũ dùng: process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000'
// rồi tự append '/api/v1'. Giữ nguyên cùng cơ chế để không phá vỡ env đang có.
// .env có thể đặt `http://localhost:5000` HOẶC `http://localhost:5000/api/v1` (docker-compose, .env.local).
// Chuẩn hoá để không bị `/api/v1/api/v1/...` (404 ⇒ trang luôn rơi về dữ liệu dự phòng).
const RAW_API = (process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000').replace(/\/+$/, '');
const API_ROOT = RAW_API.endsWith('/api/v1') ? RAW_API : `${RAW_API}/api/v1`;

async function safeFetch(path: string, signal?: AbortSignal, init?: RequestInit): Promise<Response> {
  return fetch(`${API_ROOT}${path}`, { signal, ...init });
}

/** Lấy danh sách Doll. Trả mảng rỗng khi 5xx / lỗi mạng (đã fallback sang Nàng Tấm). */
export async function fetchDolls(signal?: AbortSignal): Promise<DollSummary[]> {
  try {
    const res = await safeFetch('/collections', signal);
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    const data: unknown = await res.json();
    if (!Array.isArray(data)) throw new Error('Response is not an array');
    return data as DollSummary[];
  } catch (err) {
    if ((err as { name?: string }).name === 'AbortError') throw err;
    return [FALLBACK_NANG_TAM_SUMMARY];
  }
}

/**
 * Lấy chi tiết Doll theo slug. Trả:
 * - `null` nếu 404 (KHÔNG fallback — để caller phân biệt "không có doll" với "lỗi mạng").
 * - `DollDetail` khi 200.
 * - Fallback Nàng Tấm khi lỗi mạng / 5xx (giúp UI không trắng khi mất mạng).
 */
export async function fetchDoll(slug: string, signal?: AbortSignal): Promise<DollDetail | null> {
  try {
    const res = await safeFetch(`/collections/${encodeURIComponent(slug)}`, signal);
    if (res.status === 404) return null;
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    const data: unknown = await res.json();
    return data as DollDetail;
  } catch (err) {
    if ((err as { name?: string }).name === 'AbortError') throw err;
    // Chỉ fallback khi slug đúng "nang-tam" — tránh hiển thị sai dữ liệu cho slug khác.
    if (slug === FALLBACK_NANG_TAM_DETAIL.slug) return FALLBACK_NANG_TAM_DETAIL;
    return null;
  }
}