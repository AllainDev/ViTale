'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { ImageOff, Plus } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { listDolls, type DollAdminSummary } from '@/lib/adminDolls';
import StatusChip, { ModelChip } from '@/components/admin/dolls/StatusChip';

export default function AdminDollsPage() {
  const [dolls, setDolls] = useState<DollAdminSummary[] | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let cancelled = false;
    listDolls()
      .then(d => { if (!cancelled) setDolls(d); })
      .catch(err => { if (!cancelled) { setError(adminErrorText(err)); setDolls([]); } });
    return () => { cancelled = true; };
  }, []);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-bold text-gray-800">Búp bê</h1>
        <Link href="/admin/products?new=doll" className="inline-flex items-center gap-1 rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white">
          <Plus size={16} /> Tạo búp bê mới
        </Link>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</p>}

      {dolls === null ? (
        <p className="text-gray-500">Đang tải…</p>
      ) : dolls.length === 0 ? (
        <div className="rounded-xl border border-gray-200 bg-white p-8 text-center text-gray-600 shadow-sm">
          Chưa có búp bê nào. Tạo búp bê đầu tiên ở trang Sản phẩm.
        </div>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
          {dolls.map(d => (
            <Link key={d.productId} href={`/admin/dolls/detail?id=${d.productId}`}
              className="group overflow-hidden rounded-xl border border-gray-200 bg-white shadow-sm transition-shadow hover:shadow-md">
              <div className="aspect-[4/3] w-full bg-gray-100">
                {d.coverImageUrl ? (
                  // eslint-disable-next-line @next/next/no-img-element -- ảnh R2/ngoài, admin không cần tối ưu next/image
                  <img src={d.coverImageUrl} alt="" className="h-full w-full object-cover" />
                ) : (
                  <div className="flex h-full w-full items-center justify-center text-gray-400"><ImageOff size={32} aria-hidden="true" /></div>
                )}
              </div>
              <div className="space-y-2 p-4">
                <div>
                  <h2 className="font-semibold text-gray-800 group-hover:text-blue-700">{d.nameVi || d.name}</h2>
                  {d.nameVi && <p className="text-xs text-gray-500">{d.name}</p>}
                  <p className="font-mono text-xs text-gray-500">{d.slug ?? '— chưa có slug —'}</p>
                </div>
                <div className="flex flex-wrap gap-1.5">
                  <ModelChip model={d.model} />
                  <StatusChip tone="gray">Còn trống {d.tokens.available}</StatusChip>
                  <StatusChip tone="green">Đã kích hoạt {d.tokens.claimed}</StatusChip>
                  {d.tokens.revoked > 0 && <StatusChip tone="redSoft">Thu hồi {d.tokens.revoked}</StatusChip>}
                  {d.isDeleted && <StatusChip tone="black">Đã ẩn</StatusChip>}
                </div>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
