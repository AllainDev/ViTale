'use client';

import { useMemo } from 'react';
import { ChevronFirst, ChevronLast, ChevronLeft, ChevronRight } from 'lucide-react';

interface AdminPaginationProps {
  page: number;
  pageSize: number;
  total: number;
  onChange: (page: number, pageSize: number) => void;
  /** Nhãn i18n; mặc định tiếng Việt. */
  labels?: {
    showing?: string; // "Hiển thị {from}–{to} / {total}"
    first?: string;
    prev?: string;
    next?: string;
    last?: string;
    page?: string; // "Trang"
    pageSize?: string; // "Số dòng"
    current?: (n: number) => string; // aria-label cho nút số trang
  };
}

const PAGE_SIZES = [10, 20, 50, 100];

function buildPageList(page: number, totalPages: number): Array<number | 'ellipsis'> {
  if (totalPages <= 7) return Array.from({ length: totalPages }, (_, i) => i + 1);
  const items: Array<number | 'ellipsis'> = [1];
  const start = Math.max(2, page - 1);
  const end = Math.min(totalPages - 1, page + 1);
  if (start > 2) items.push('ellipsis');
  for (let i = start; i <= end; i++) items.push(i);
  if (end < totalPages - 1) items.push('ellipsis');
  items.push(totalPages);
  return items;
}

/** V29: phân trang thống nhất cho mọi danh sách admin. Sync URL qua parent hook. */
export function AdminPagination({
  page, pageSize, total, onChange, labels,
}: AdminPaginationProps) {
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const pages = useMemo(() => buildPageList(page, totalPages), [page, totalPages]);

  const from = total === 0 ? 0 : (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, total);
  const showing = (labels?.showing ?? 'Hiển thị {from}–{to} / {total}')
    .replace('{from}', String(from))
    .replace('{to}', String(to))
    .replace('{total}', String(total));

  if (total === 0) return null;

  return (
    <div className="flex flex-wrap items-center justify-between gap-3 mt-4">
      <p className="text-sm text-chu-phu">{showing}</p>
      <div className="flex items-center gap-1">
        <button
          type="button"
          aria-label={labels?.first ?? 'Trang đầu'}
          disabled={page === 1}
          onClick={() => onChange(1, pageSize)}
          className="h-9 w-9 flex items-center justify-center rounded-lg disabled:opacity-40 hover:bg-hong-phan/40 neu-raised"
        >
          <ChevronFirst className="h-4 w-4" aria-hidden="true" />
        </button>
        <button
          type="button"
          aria-label={labels?.prev ?? 'Trang trước'}
          disabled={page === 1}
          onClick={() => onChange(page - 1, pageSize)}
          className="h-9 w-9 flex items-center justify-center rounded-lg disabled:opacity-40 hover:bg-hong-phan/40 neu-raised"
        >
          <ChevronLeft className="h-4 w-4" aria-hidden="true" />
        </button>
        {pages.map((p, i) =>
          p === 'ellipsis' ? (
            <span key={`e${i}`} aria-hidden="true" className="px-2 text-chu-phu">…</span>
          ) : (
            <button
              key={p}
              type="button"
              aria-current={p === page ? 'page' : undefined}
              aria-label={(labels?.current ?? ((n: number) => `Trang ${n}`))(p)}
              onClick={() => onChange(p, pageSize)}
              className={`h-9 min-w-9 px-2 rounded-lg text-sm font-semibold transition-colors ${
                p === page
                  ? 'bg-hong-sen text-trang-nho'
                  : 'hover:bg-hong-phan/40 neu-raised'
              }`}
            >
              {p}
            </button>
          )
        )}
        <button
          type="button"
          aria-label={labels?.next ?? 'Trang sau'}
          disabled={page === totalPages}
          onClick={() => onChange(page + 1, pageSize)}
          className="h-9 w-9 flex items-center justify-center rounded-lg disabled:opacity-40 hover:bg-hong-phan/40 neu-raised"
        >
          <ChevronRight className="h-4 w-4" aria-hidden="true" />
        </button>
        <button
          type="button"
          aria-label={labels?.last ?? 'Trang cuối'}
          disabled={page === totalPages}
          onClick={() => onChange(totalPages, pageSize)}
          className="h-9 w-9 flex items-center justify-center rounded-lg disabled:opacity-40 hover:bg-hong-phan/40 neu-raised"
        >
          <ChevronLast className="h-4 w-4" aria-hidden="true" />
        </button>
      </div>
      <label className="flex items-center gap-2 text-sm text-chu-phu">
        <span>{labels?.pageSize ?? 'Số dòng'}</span>
        <select
          aria-label={labels?.pageSize ?? 'Số dòng'}
          value={pageSize}
          onChange={(e) => onChange(1, Number(e.target.value))}
          className="bg-white border border-muc/15 rounded-lg px-2 py-1 text-sm"
        >
          {PAGE_SIZES.map((n) => (
            <option key={n} value={n}>{n}</option>
          ))}
        </select>
      </label>
    </div>
  );
}