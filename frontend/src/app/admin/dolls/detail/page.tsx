'use client';

import { Suspense, useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { usePathname, useRouter, useSearchParams } from 'next/navigation';
import { ArrowLeft, ImageOff, Pencil } from 'lucide-react';
import { adminFetch, adminErrorText } from '@/lib/adminApi';
import { getDoll, type DollAdminDetail } from '@/lib/adminDolls';
import StatusChip, { ModelChip } from '@/components/admin/dolls/StatusChip';
import DollModelTab from '@/components/admin/dolls/DollModelTab';
import DollTokensTab from '@/components/admin/dolls/DollTokensTab';

type Tab = 'info' | 'model' | 'qr';
const TABS: { id: Tab; label: string }[] = [
  { id: 'info', label: 'Thông tin' },
  { id: 'model', label: 'Model 3D' },
  { id: 'qr', label: 'Mã QR' },
];

interface ProductInfo {
  name: string; nameVi: string | null; slug: string | null; region: string; price: string | null;
  heightCm: number | null; images: unknown[];
}

function InfoTab({ productId }: { productId: string }) {
  const [p, setP] = useState<ProductInfo | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let cancelled = false;
    adminFetch<ProductInfo>(`/admin/products/${productId}`)
      .then(d => { if (!cancelled) setP(d); })
      .catch(err => { if (!cancelled) setError(adminErrorText(err)); });
    return () => { cancelled = true; };
  }, [productId]);

  if (error) return <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</p>;
  if (!p) return <p className="text-gray-500">Đang tải…</p>;

  const rows: [string, React.ReactNode][] = [
    ['Tên (EN)', p.name],
    ['Tên (VI)', p.nameVi || '—'],
    ['Slug', <span key="slug" className="font-mono text-xs">{p.slug || '—'}</span>],
    ['Vùng', p.region || '—'],
    ['Giá', p.price || '—'],
    ['Chiều cao', p.heightCm ? `${p.heightCm} cm` : '—'],
    ['Số ảnh', p.images?.length ?? 0],
  ];

  return (
    <div className="space-y-3">
      {!p.slug && (
        <p className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
          Thiếu slug — trang khách không mở được búp bê này.
        </p>
      )}
      <div className="rounded-xl border border-gray-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <tbody>
            {rows.map(([k, v]) => (
              <tr key={k} className="border-b border-gray-100 last:border-0">
                <th scope="row" className="w-40 px-4 py-2.5 text-left font-medium text-gray-500">{k}</th>
                <td className="px-4 py-2.5 text-gray-800">{v}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

function DollDetail() {
  const router = useRouter();
  const pathname = usePathname();
  const params = useSearchParams();
  const id = params.get('id') ?? '';
  const tabParam = params.get('tab');
  const tab: Tab = tabParam === 'model' || tabParam === 'qr' ? tabParam : 'info';

  const [doll, setDoll] = useState<DollAdminDetail | null>(null);
  const [error, setError] = useState('');

  const reload = useCallback(async () => {
    try {
      setDoll(await getDoll(id));
      setError('');
    } catch (err) {
      setError(adminErrorText(err));
    }
  }, [id]);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải búp bê khi mount
  useEffect(() => { void reload(); }, [reload]);

  const setTab = (t: Tab) => router.replace(`${pathname}?id=${encodeURIComponent(id)}&tab=${t}`, { scroll: false });

  if (error && !doll) {
    return <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</p>;
  }
  if (!doll) return <p className="text-gray-500">Đang tải…</p>;

  return (
    <div className="space-y-6">
      <Link href="/admin/dolls" className="inline-flex items-center gap-1 text-sm text-gray-600 hover:text-gray-900">
        <ArrowLeft size={14} /> Tất cả búp bê
      </Link>

      <div className="flex flex-wrap items-center gap-4 rounded-xl border border-gray-200 bg-white p-4 shadow-sm">
        <div className="h-16 w-16 shrink-0 overflow-hidden rounded-lg bg-gray-100">
          {doll.coverImageUrl ? (
            // eslint-disable-next-line @next/next/no-img-element -- ảnh R2/ngoài
            <img src={doll.coverImageUrl} alt="" className="h-full w-full object-cover" />
          ) : (
            <div className="flex h-full w-full items-center justify-center text-gray-400"><ImageOff size={20} aria-hidden="true" /></div>
          )}
        </div>
        <div className="min-w-0 flex-1 space-y-1.5">
          <h1 className="text-xl font-bold text-gray-800">{doll.nameVi || doll.name}</h1>
          <div className="flex flex-wrap gap-1.5">
            <ModelChip model={doll.model} />
            <StatusChip tone="gray">Còn trống {doll.tokens.available}</StatusChip>
            <StatusChip tone="green">Đã kích hoạt {doll.tokens.claimed}</StatusChip>
            {doll.tokens.revoked > 0 && <StatusChip tone="redSoft">Thu hồi {doll.tokens.revoked}</StatusChip>}
            {doll.isDeleted && <StatusChip tone="black">Đã ẩn</StatusChip>}
          </div>
        </div>
        <Link href={`/admin/products?edit=${doll.productId}`}
          className="inline-flex items-center gap-1 rounded-md border border-gray-300 bg-white px-3 py-2 text-sm text-gray-700 hover:bg-gray-50">
          <Pencil size={14} /> Sửa thông tin &amp; ảnh
        </Link>
      </div>

      <div role="tablist" aria-label="Mục búp bê" className="flex gap-1 border-b border-gray-200">
        {TABS.map(t => (
          <button key={t.id} type="button" role="tab" id={`tab-${t.id}`} aria-selected={tab === t.id} aria-controls={`panel-${t.id}`}
            onClick={() => setTab(t.id)}
            className={`-mb-px border-b-2 px-4 py-2 text-sm font-medium ${tab === t.id ? 'border-blue-600 text-blue-700' : 'border-transparent text-gray-600 hover:text-gray-900'}`}>
            {t.label}
          </button>
        ))}
      </div>

      <div role="tabpanel" id={`panel-${tab}`} aria-labelledby={`tab-${tab}`}>
        {tab === 'info' && <InfoTab productId={doll.productId} />}
        {tab === 'model' && (
          <DollModelTab
            key={`${doll.model?.id ?? 'none'}-${doll.model?.updatedAt ?? ''}`}
            doll={doll}
            onChanged={reload}
          />
        )}
        {tab === 'qr' && (
          <DollTokensTab doll={doll} onGoToModel={() => setTab('model')} onCountsChanged={() => void reload()} />
        )}
      </div>
    </div>
  );
}

export default function AdminDollDetailPage() {
  return (
    <Suspense fallback={<p className="text-gray-500">Đang tải…</p>}>
      <DollDetail />
    </Suspense>
  );
}
