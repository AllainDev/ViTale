'use client';

import { useState } from 'react';
import { ChevronUp, ChevronDown, Trash2, Image as ImageIcon, X, Upload } from 'lucide-react';
import FileDropzone from '@/components/admin/FileDropzone';

type ProductImage = {
  id: string;
  url: string;
  altEn: string;
  altVi: string;
  captionEn?: string | null;
  captionVi?: string | null;
  sortOrder: number;
};

type Props = {
  productId: string;
  images: ProductImage[];
  onChange: (images: ProductImage[]) => void;
  onUploadUrl: (url: string) => Promise<string>; // Upload returns new image id+url via POST
};

export default function ProductImagesManager({ productId, images, onChange, onUploadUrl }: Props) {
  const [showAdd, setShowAdd] = useState(false);
  const [pendingUpload, setPendingUpload] = useState<{ url: string; altEn: string; altVi: string; captionEn: string; captionVi: string } | null>(null);
  const [saving, setSaving] = useState(false);
  const [deletingId, setDeletingId] = useState<string | null>(null);
  const [error, setError] = useState<string>('');

  const getHeaders = () => ({
    'Authorization': `Bearer ${localStorage.getItem('vitale_admin_token')}`,
    'Content-Type': 'application/json',
  });

  // Sau khi FileDropzone upload xong → mở mini-form nhập alt/caption
  const handleUploadSuccess = (url: string) => {
    setPendingUpload({ url, altEn: '', altVi: '', captionEn: '', captionVi: '' });
    setShowAdd(true);
    setError('');
  };

  const confirmAddImage = async () => {
    if (!pendingUpload) return;
    if (!pendingUpload.altEn.trim() || !pendingUpload.altVi.trim()) {
      setError('Alt EN và Alt VI là bắt buộc.');
      return;
    }
    setSaving(true);
    setError('');
    try {
      const res = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/products/${productId}/images`, {
        method: 'POST',
        headers: getHeaders(),
        body: JSON.stringify({
          url: pendingUpload.url,
          altEn: pendingUpload.altEn.trim(),
          altVi: pendingUpload.altVi.trim(),
          captionEn: pendingUpload.captionEn.trim() || null,
          captionVi: pendingUpload.captionVi.trim() || null,
        }),
      });
      if (!res.ok) {
        const body = await res.text();
        throw new Error(body || `HTTP ${res.status}`);
      }
      const created: ProductImage = await res.json();
      onChange([...images, created]);
      setPendingUpload(null);
      setShowAdd(false);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setSaving(false);
    }
  };

  const cancelAddImage = () => {
    setPendingUpload(null);
    setShowAdd(false);
    setError('');
  };

  const move = async (index: number, direction: -1 | 1) => {
    const next = [...images];
    const j = index + direction;
    if (j < 0 || j >= next.length) return;
    [next[index], next[j]] = [next[j], next[index]];
    onChange(next); // optimistic
    try {
      const res = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/products/${productId}/images/order`, {
        method: 'PUT',
        headers: getHeaders(),
        body: JSON.stringify({ orderedIds: next.map((i) => i.id) }),
      });
      if (!res.ok) {
        // rollback
        const reverted = [...images];
        onChange(reverted);
      }
    } catch {
      onChange(images);
    }
  };

  const confirmDelete = async () => {
    if (!deletingId) return;
    try {
      const res = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/products/${productId}/images/${deletingId}`, {
        method: 'DELETE',
        headers: { 'Authorization': `Bearer ${localStorage.getItem('vitale_admin_token')}` },
      });
      if (res.ok || res.status === 204) {
        onChange(images.filter((i) => i.id !== deletingId));
      }
    } finally {
      setDeletingId(null);
    }
  };

  return (
    <div className="bg-blue-50/30 border border-blue-200 rounded p-4">
      <div className="flex justify-between items-center mb-3">
        <label className="block text-sm font-semibold text-gray-800">
          Bộ ảnh sản phẩm
          <span className="ml-2 text-xs text-gray-500 font-normal">({images.length} ảnh)</span>
        </label>
        <button
          type="button"
          onClick={() => setShowAdd((v) => !v)}
          className="bg-blue-600 hover:bg-blue-700 text-white px-3 py-1.5 text-xs rounded flex items-center gap-1 transition-colors"
        >
          <Upload size={14} /> Thêm ảnh
        </button>
      </div>

      {showAdd && (
        <div className="mb-4 p-3 bg-white border border-blue-300 rounded">
          {!pendingUpload ? (
            <FileDropzone
              uploadUrl="/admin/upload-product-image"
              accept={{ 'image/*': ['.png', '.jpg', '.jpeg', '.webp'] }}
              maxSizeMB={5}
              label="Kéo thả hoặc chọn ảnh để thêm vào bộ ảnh"
              onSuccess={handleUploadSuccess}
            />
          ) : (
            <div className="space-y-2">
              <div className="flex items-center gap-2">
                <img src={pendingUpload.url} alt="preview" className="w-14 h-14 rounded object-cover border" />
                <code className="text-xs text-gray-500 truncate flex-1">{pendingUpload.url}</code>
                <button type="button" onClick={cancelAddImage} className="p-1 hover:bg-gray-100 rounded text-gray-500" title="Huỷ">
                  <X size={16} />
                </button>
              </div>
              <div className="grid grid-cols-2 gap-2">
                <input
                  type="text"
                  value={pendingUpload.altEn}
                  onChange={(e) => setPendingUpload({ ...pendingUpload, altEn: e.target.value })}
                  placeholder="Alt EN (bắt buộc)"
                  className="border border-gray-300 rounded px-2 py-1.5 text-sm"
                  required
                />
                <input
                  type="text"
                  value={pendingUpload.altVi}
                  onChange={(e) => setPendingUpload({ ...pendingUpload, altVi: e.target.value })}
                  placeholder="Alt VI (bắt buộc)"
                  className="border border-gray-300 rounded px-2 py-1.5 text-sm"
                  required
                />
                <input
                  type="text"
                  value={pendingUpload.captionEn}
                  onChange={(e) => setPendingUpload({ ...pendingUpload, captionEn: e.target.value })}
                  placeholder="Caption EN (tuỳ chọn)"
                  className="border border-gray-300 rounded px-2 py-1.5 text-sm"
                />
                <input
                  type="text"
                  value={pendingUpload.captionVi}
                  onChange={(e) => setPendingUpload({ ...pendingUpload, captionVi: e.target.value })}
                  placeholder="Caption VI (tuỳ chọn)"
                  className="border border-gray-300 rounded px-2 py-1.5 text-sm"
                />
              </div>
              {error && <p className="text-xs text-red-600">{error}</p>}
              <div className="flex gap-2">
                <button
                  type="button"
                  onClick={confirmAddImage}
                  disabled={saving}
                  className="bg-blue-600 hover:bg-blue-700 text-white px-3 py-1.5 text-xs rounded disabled:opacity-50"
                >
                  {saving ? 'Đang lưu...' : 'Lưu ảnh'}
                </button>
                <button
                  type="button"
                  onClick={cancelAddImage}
                  className="bg-gray-100 hover:bg-gray-200 text-gray-700 px-3 py-1.5 text-xs rounded"
                >
                  Huỷ
                </button>
              </div>
            </div>
          )}
        </div>
      )}

      {images.length === 0 ? (
        <div className="text-sm text-gray-500 italic p-4 text-center bg-white border border-dashed border-gray-300 rounded">
          <ImageIcon className="inline-block mr-2 text-gray-400" size={16} />
          Chưa có ảnh nào. Bấm &ldquo;Thêm ảnh&rdquo; để bắt đầu.
        </div>
      ) : (
        <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-3">
          {images.map((img, idx) => (
            <div
              key={img.id}
              className="bg-white border border-gray-200 rounded p-2 flex flex-col gap-1.5"
            >
              <div className="relative aspect-square bg-gray-50 rounded overflow-hidden">
                <img
                  src={img.url}
                  alt={img.altEn}
                  className="w-full h-full object-cover"
                  onError={(e) => { e.currentTarget.style.opacity = '0.3'; }}
                />
                {idx === 0 && (
                  <span className="absolute top-1 left-1 bg-yellow-400 text-yellow-900 text-[10px] font-bold uppercase px-1.5 py-0.5 rounded">
                    Ảnh bìa
                  </span>
                )}
              </div>
              <div className="text-[11px] text-gray-500 truncate" title={img.altEn}>
                <strong>EN:</strong> {img.altEn || '(trống)'}
              </div>
              <div className="text-[11px] text-gray-500 truncate" title={img.altVi}>
                <strong>VI:</strong> {img.altVi || '(trống)'}
              </div>
              <div className="flex justify-between items-center mt-1">
                <div className="flex gap-0.5">
                  <button
                    type="button"
                    onClick={() => move(idx, -1)}
                    disabled={idx === 0}
                    className="p-1 text-gray-500 hover:bg-gray-100 rounded disabled:opacity-30"
                    title="Lên"
                  >
                    <ChevronUp size={14} />
                  </button>
                  <button
                    type="button"
                    onClick={() => move(idx, 1)}
                    disabled={idx === images.length - 1}
                    className="p-1 text-gray-500 hover:bg-gray-100 rounded disabled:opacity-30"
                    title="Xuống"
                  >
                    <ChevronDown size={14} />
                  </button>
                </div>
                <button
                  type="button"
                  onClick={() => setDeletingId(img.id)}
                  className="p-1 text-red-500 hover:bg-red-50 rounded"
                  title="Xoá"
                >
                  <Trash2 size={14} />
                </button>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Modal xác nhận xoá ảnh */}
      {deletingId && (
        <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-[60] p-4 backdrop-blur-sm">
          <div className="bg-white rounded-xl shadow-2xl max-w-sm w-full p-6 text-center">
            <div className="w-14 h-14 bg-red-100 rounded-full flex items-center justify-center mx-auto mb-3">
              <Trash2 className="w-7 h-7 text-red-600" />
            </div>
            <h3 className="text-lg font-bold text-gray-800 mb-2">Xoá ảnh?</h3>
            <p className="text-gray-500 mb-5 text-sm">Ảnh sẽ bị xoá khỏi bộ ảnh sản phẩm. Không thể hoàn tác.</p>
            <div className="flex gap-3 justify-center">
              <button onClick={() => setDeletingId(null)} className="px-4 py-2 rounded-full font-semibold text-gray-600 bg-gray-100 hover:bg-gray-200 transition-colors flex-1">
                Huỷ
              </button>
              <button onClick={confirmDelete} className="px-4 py-2 rounded-full font-semibold text-white bg-red-600 hover:bg-red-700 transition-colors flex-1">
                Xoá
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}