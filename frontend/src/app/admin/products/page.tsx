'use client';

import { useEffect, useState } from 'react';
import { Search, Edit2, Trash2, X, Plus, Image as ImageIcon, HelpCircle } from 'lucide-react';
import FileDropzone from '@/components/admin/FileDropzone';
import ProductImagesManager from './ProductImagesManager';
import { formatPrice } from '@/lib/utils';

const PRODUCT_TYPES = [
  { value: 'Doll', label: '🪆 Búp bê (Doll)' },
  { value: 'PassportCover', label: '📔 Vỏ hộ chiếu' },
];

type ProductImage = {
  id: string;
  url: string;
  altEn: string;
  altVi: string;
  captionEn?: string | null;
  captionVi?: string | null;
  sortOrder: number;
};

type OutfitRow = { name?: string; note?: string };
type AccessoryText = { en?: string; vi?: string };

type Product = {
  id: string;
  name: string;
  nameVi?: string;
  region: string;
  slug?: string;
  subtitleEn?: string;
  subtitleVi?: string;
  description?: string;
  descriptionVi?: string;
  storyEn?: string;
  storyVi?: string;
  stampText?: string;
  material?: string;
  materialVi?: string;
  careEn?: string;
  careVi?: string;
  heightCm?: number | null;
  weightGrams?: number | null;
  price?: string;
  imageUrl?: string;
  isHighlight?: boolean;
  sku?: string;
  productType?: string;
  outfitEn?: OutfitRow[];
  outfitVi?: OutfitRow[];
  accessories?: AccessoryText[];
  images?: ProductImage[];
  modelId?: string | null;
};

type CharacterOption = { id: string; name: string; modelUrl?: string };

// Bỏ dấu + chuẩn hoá slug kiểu ASCII (dùng cho gợi ý từ tên).
const DIACRITIC_MAP: Record<string, string> = {
  'à':'a','á':'a','ả':'a','ã':'a','ạ':'a',
  'ă':'a','ắ':'a','ặ':'a','ằ':'a','ẳ':'a','ẵ':'a','â':'a','ấ':'a','ầ':'a','ẩ':'a','ẫ':'a','ậ':'a',
  'è':'e','é':'e','ẻ':'e','ẽ':'e','ẹ':'e',
  'ê':'e','ế':'e','ề':'e','ể':'e','ễ':'e','ệ':'e',
  'ì':'i','í':'i','ỉ':'i','ĩ':'i','ị':'i',
  'ò':'o','ó':'o','ỏ':'o','õ':'o','ọ':'o',
  'ô':'o','ố':'o','ồ':'o','ổ':'o','ỗ':'o','ộ':'o',
  'ơ':'o','ớ':'o','ờ':'o','ở':'o','ỡ':'o','ợ':'o',
  'ù':'u','ú':'u','ủ':'u','ũ':'u','ụ':'u',
  'ư':'u','ứ':'u','ừ':'u','ử':'u','ữ':'u','ự':'u',
  'ỳ':'y','ý':'y','ỷ':'y','ỹ':'y','ỵ':'y',
  'đ':'d',
};
function suggestSlug(input: string): string {
  if (!input) return '';
  const lower = input.toLowerCase();
  let out = '';
  for (const ch of lower) {
    if (DIACRITIC_MAP[ch]) out += DIACRITIC_MAP[ch];
    else if (/[a-z0-9]/.test(ch)) out += ch;
    else if (ch === ' ' || ch === '-' || ch === '_') out += '-';
  }
  return out.replace(/-+/g, '-').replace(/^-+|-+$/g, '').slice(0, 80);
}

export default function AdminProductsPage() {
  const [products, setProducts] = useState<Product[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  const pageSize = 10;

  const [editingProduct, setEditingProduct] = useState<Product | Partial<Product> | null>(null);
  const [uploadedUrl, setUploadedUrl] = useState<string>('');
  const [slugTouched, setSlugTouched] = useState(false);
  const [fullProduct, setFullProduct] = useState<Product | null>(null);
  const [characterOptions, setCharacterOptions] = useState<CharacterOption[]>([]);

  const [deleteConfirmId, setDeleteConfirmId] = useState<string | null>(null);
  const [toastMsg, setToastMsg] = useState<{ text: string, type: 'success' | 'error' } | null>(null);
  const showToast = (text: string, type: 'success' | 'error' = 'success') => { setToastMsg({ text, type }); setTimeout(() => setToastMsg(null), 3000); };

  const getHeaders = () => ({
    'Authorization': `Bearer ${localStorage.getItem('vitale_admin_token')}`
  });

  const fetchProducts = async () => {
    setLoading(true);
    try {
      const res = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/products?page=${page}&pageSize=${pageSize}&search=${encodeURIComponent(search)}`, {
        headers: getHeaders()
      });
      if (res.ok) {
        const data = await res.json();
        setProducts(data.data || []);
        setTotal(data.total || 0);
      }
    } catch { /* non-critical */ }
    setLoading(false);
  };

  // Tải danh sách Character (model 3D) cho dropdown. Lấy page lớn (200) thay vì paginate.
  const fetchCharacters = async () => {
    try {
      const res = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/characters?page=1&pageSize=200`, {
        headers: getHeaders()
      });
      if (res.ok) {
        const data = await res.json();
        setCharacterOptions(data.data || []);
      }
    } catch { /* non-critical */ }
  };

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- fetch khi mount/khi bộ lọc đổi — setLoading trước request là chủ ý
    fetchProducts();
  }, [page, search]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- chỉ chạy 1 lần khi mount để populate dropdown Model 3D
    fetchCharacters();
  }, []);

  const fetchFullProduct = async (id: string) => {
    try {
      const res = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/products/${id}`, { headers: getHeaders() });
      if (res.ok) {
        const data = await res.json();
        setFullProduct(data);
        setEditingProduct((prev) => ({ ...(prev || {}), ...data, images: data.images ?? [] }));
      }
    } catch { /* ignore */ }
  };

  const confirmDelete = async () => {
    if (!deleteConfirmId) return;
    try {
      const res = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/products/${deleteConfirmId}`, {
        method: 'DELETE',
        headers: getHeaders()
      });
      if (res.ok) {
        showToast('Đã xóa sản phẩm', 'success');
        fetchProducts();
      } else {
        showToast('Có lỗi xảy ra khi xóa', 'error');
      }
    } catch {
      showToast('Có lỗi xảy ra khi xóa', 'error');
    }
    setDeleteConfirmId(null);
  };

  const handleDelete = (id: string) => setDeleteConfirmId(id);

  const openEdit = (p: Product) => {
    setEditingProduct(p);
    setUploadedUrl(p.imageUrl || '');
    setSlugTouched(true); // đang sửa sản phẩm đã có → không auto-đè slug
    setFullProduct(null);
    fetchFullProduct(p.id);
  };

  const openCreate = () => {
    setEditingProduct({ productType: 'PassportCover' });
    setUploadedUrl('');
    setSlugTouched(false);
    setFullProduct(null);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingProduct) return;

    const isEditing = !!(editingProduct as Product).id;
    const url = isEditing
      ? `${process.env.NEXT_PUBLIC_API_URL}/admin/products/${(editingProduct as Product).id}`
      : `${process.env.NEXT_PUBLIC_API_URL}/admin/products`;

    // Lọc bỏ các dòng outfit/accessories trống.
    const cleanOutfit = (rows: OutfitRow[] | undefined): OutfitRow[] | undefined =>
      rows?.filter((o) => o.name && o.name.trim()).map((o) => ({ name: o.name!.trim(), note: o.note?.trim() || undefined }));
    const cleanAccess = (rows: AccessoryText[] | undefined): AccessoryText[] | undefined =>
      rows?.filter((a) => (a.en && a.en.trim()) || (a.vi && a.vi.trim())).map((a) => ({ en: a.en?.trim() || '', vi: a.vi?.trim() || '' }));

    const isDoll = editingProduct.productType === 'Doll';

    const payload: Record<string, unknown> = {
      name: editingProduct.name || '',
      region: editingProduct.region || '',
      productType: (editingProduct as Product).productType || 'PassportCover',
      sku: editingProduct.sku || null,
      description: editingProduct.description || '',
      material: editingProduct.material || '',
      price: (editingProduct.price || '').toString(),
      imageUrl: uploadedUrl || editingProduct.imageUrl || '',
      isHighlight: editingProduct.isHighlight || false,
    };

    // Slug và các trường Doll: chỉ gửi khi Doll HOẶC nếu giá trị đã được nhập cho PassportCover.
    if (isDoll) {
      payload.slug = editingProduct.slug || null;
      payload.nameVi = editingProduct.nameVi || null;
      payload.subtitleEn = editingProduct.subtitleEn || null;
      payload.subtitleVi = editingProduct.subtitleVi || null;
      payload.descriptionVi = editingProduct.descriptionVi || null;
      payload.storyEn = editingProduct.storyEn || null;
      payload.storyVi = editingProduct.storyVi || null;
      payload.stampText = editingProduct.stampText || null;
      payload.materialVi = editingProduct.materialVi || null;
      payload.careEn = editingProduct.careEn || null;
      payload.careVi = editingProduct.careVi || null;
      payload.heightCm = editingProduct.heightCm ?? null;
      payload.weightGrams = editingProduct.weightGrams ?? null;
      // P03a — modelId (Guid?): null = xoá link, có giá trị = link với Character.
      payload.modelId = editingProduct.modelId || null;
      payload.outfitEn = cleanOutfit(editingProduct.outfitEn) ?? [];
      payload.outfitVi = cleanOutfit(editingProduct.outfitVi) ?? [];
      payload.accessories = cleanAccess(editingProduct.accessories) ?? [];
    }

    try {
      const res = await fetch(url, {
        method: isEditing ? 'PUT' : 'POST',
        headers: { ...getHeaders(), 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      if (res.ok) {
        setEditingProduct(null);
        setUploadedUrl('');
        setFullProduct(null);
        setSlugTouched(false);
        showToast('Lưu sản phẩm thành công!', 'success');
        fetchProducts();
      } else {
        const errBody = await res.json().catch(() => null);
        showToast(errBody?.message || 'Có lỗi xảy yi khi lưu.', 'error');
      }
    } catch (e) {
      console.error(e);
      showToast('Có lỗi xảy yi khi lưu.', 'error');
    }
  };

  const totalPages = Math.ceil(total / pageSize);
  const isEditingDoll = !!(editingProduct && (editingProduct as Product).id && (editingProduct as Product).productType === 'Doll');
  const editingProductId = (editingProduct as Product)?.id;

  return (
    <div>
      {toastMsg && (
        <div className={`fixed top-4 right-4 text-white px-6 py-3 rounded shadow-lg z-50 animate-fadeIn ${toastMsg.type === 'success' ? 'bg-emerald-600' : 'bg-red-600'}`}>
          {toastMsg.text}
        </div>
      )}
      {/* Header */}
      <div className="mb-6 flex justify-between items-center">
        <div>
          <h1 className="text-2xl font-bold text-gray-800 m-0">Sản phẩm</h1>
        </div>
        <ol className="flex text-sm text-gray-500">
          <li><a href="/admin/dashboard" className="text-blue-600 hover:underline">Home</a></li>
          <li className="px-2">/</li>
          <li className="text-gray-400">Sản phẩm</li>
        </ol>
      </div>

      {/* Card */}
      <div className="bg-white rounded border-t-4 border-blue-600 shadow-sm">
        <div className="p-4 border-b border-gray-200 flex justify-between items-center bg-white">
          <h3 className="font-semibold text-gray-700">Danh sách sản phẩm</h3>
          <button
            onClick={openCreate}
            className="bg-blue-600 text-white px-3 py-1.5 text-sm rounded hover:bg-blue-700 transition-colors flex items-center gap-1 shadow-sm"
          >
            <Plus size={16} /> Thêm mới
          </button>
        </div>

        <div className="p-4">
          {/* Search */}
          <div className="flex justify-end mb-4">
            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400 w-4 h-4" />
              <input
                type="text"
                placeholder="Tìm kiếm..."
                value={search}
                onChange={(e) => { setSearch(e.target.value); setPage(1); }}
                className="w-64 border border-gray-300 rounded pl-9 pr-3 py-1.5 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none transition-all"
              />
            </div>
          </div>

          {/* Table */}
          <div className="overflow-x-auto border border-gray-200 rounded-sm">
            <table className="w-full text-left text-sm whitespace-nowrap">
              <thead>
                <tr className="bg-gray-100 text-gray-700 border-b border-gray-200">
                  <th className="p-3 font-semibold">Hình ảnh</th>
                  <th className="p-3 font-semibold">Tên SP</th>
                  <th className="p-3 font-semibold">Loại</th>
                  <th className="p-3 font-semibold">Khu vực</th>
                  <th className="p-3 font-semibold">Giá</th>
                  <th className="p-3 font-semibold">Model 3D</th>
                  <th className="p-3 font-semibold text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {loading ? (
                  <tr><td colSpan={7} className="p-8 text-center text-gray-500">Đang tải...</td></tr>
                ) : products.length === 0 ? (
                  <tr><td colSpan={7} className="p-8 text-center text-gray-500">Không tìm thấy dữ liệu</td></tr>
                ) : (
                  products.map(p => (
                    <tr key={p.id} className="border-b border-gray-100 hover:bg-gray-50 transition-colors">
                      <td className="p-3">
                        {p.imageUrl ? (
                          <img
                            src={p.imageUrl}
                            alt={p.name}
                            className="w-10 h-10 rounded border border-gray-200 object-cover"
                            onError={(e) => { e.currentTarget.src = '/placeholder-product.png'; e.currentTarget.onerror = null; }}
                          />
                        ) : (
                          <div className="w-10 h-10 rounded border border-gray-200 bg-gray-50 flex items-center justify-center">
                            <ImageIcon className="text-gray-400 w-5 h-5" />
                          </div>
                        )}
                      </td>
                      <td className="p-3">
                        <span className="font-medium text-gray-800">{p.name}</span>
                        {p.isHighlight && <span className="ml-2 text-[10px] uppercase font-bold bg-green-100 text-green-700 px-1.5 py-0.5 rounded">Nổi bật</span>}
                        {p.sku && <div className="text-xs text-gray-400 mt-0.5">SKU: {p.sku}</div>}
                      </td>
                      <td className="p-3">
                        {p.productType === 'Doll'
                          ? <span className="inline-flex items-center gap-1 text-indigo-700 bg-indigo-50 px-2 py-0.5 rounded text-xs font-semibold">🪆 Búp bê</span>
                          : <span className="inline-flex items-center gap-1 text-gray-500 bg-gray-100 px-2 py-0.5 rounded text-xs">📔 Vỏ hộ chiếu</span>
                        }
                      </td>
                      <td className="p-3 text-gray-600">{p.region}</td>
                      <td className="p-3 font-medium text-gray-800">{formatPrice(p.price)}</td>
                      <td className="p-3 text-gray-600 text-xs">
                        {p.modelId
                          ? (characterOptions.find((c) => c.id === p.modelId)?.name ?? <span className="italic text-gray-400">(model không tồn tại)</span>)
                          : <span className="italic text-gray-400">— chưa gán —</span>}
                      </td>
                      <td className="p-3 text-right">
                        <button onClick={() => openEdit(p)} className="p-1.5 text-blue-600 hover:bg-blue-50 rounded transition-colors mx-1" title="Sửa"><Edit2 size={16} /></button>
                        <button onClick={() => handleDelete(p.id)} className="p-1.5 text-red-600 hover:bg-red-50 rounded transition-colors mx-1" title="Xóa"><Trash2 size={16} /></button>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>

          {/* Pagination */}
          {totalPages > 1 && (
            <div className="mt-4 flex items-center justify-between text-sm text-gray-600">
              <div>Đang xem {(page - 1) * pageSize + 1} - {Math.min(page * pageSize, total)} / {total}</div>
              <div className="flex">
                <button disabled={page === 1} onClick={() => setPage(p => p - 1)} className="px-3 py-1.5 border border-gray-300 rounded-l hover:bg-gray-50 disabled:opacity-50 disabled:bg-gray-100 transition-colors">Trước</button>
                <button disabled={page === totalPages} onClick={() => setPage(p => p + 1)} className="px-3 py-1.5 border border-gray-300 border-l-0 rounded-r hover:bg-gray-50 disabled:opacity-50 disabled:bg-gray-100 transition-colors">Sau</button>
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Modal Edit/Add */}
      {editingProduct && (
        <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4 backdrop-blur-sm">
          <div className="bg-white rounded shadow-xl max-w-3xl w-full max-h-[90vh] overflow-y-auto border-t-4 border-blue-600 flex flex-col">
            <div className="p-4 border-b border-gray-200 flex justify-between items-center sticky top-0 bg-white z-10">
              <h2 className="text-lg font-bold text-gray-800">{(editingProduct as Product).id ? 'Sửa sản phẩm' : 'Thêm sản phẩm'}</h2>
              <button onClick={() => { setEditingProduct(null); setFullProduct(null); }} className="p-1 hover:bg-gray-100 rounded transition-colors text-gray-500"><X size={20} /></button>
            </div>

            <div className="p-4 flex-1">
              <form id="productForm" onSubmit={handleSave} className="space-y-4">
                {/* Loại sản phẩm */}
                <div>
                  <label className="block text-sm font-semibold text-gray-700 mb-1">Loại sản phẩm <span className="text-red-500">*</span></label>
                  <div className="flex gap-3">
                    {PRODUCT_TYPES.map(pt => (
                      <label key={pt.value} className={`flex-1 flex items-center gap-2 p-3 border rounded cursor-pointer transition-all ${(editingProduct.productType || 'PassportCover') === pt.value ? 'border-blue-500 bg-blue-50 text-blue-800' : 'border-gray-200 hover:bg-gray-50'}`}>
                        <input
                          type="radio"
                          name="productType"
                          value={pt.value}
                          checked={(editingProduct.productType || 'PassportCover') === pt.value}
                          onChange={e => {
                            setEditingProduct({ ...editingProduct, productType: e.target.value });
                            setSlugTouched(false);
                          }}
                          className="accent-blue-600"
                          disabled={!!(editingProduct as Product).id}
                        />
                        <span className="text-sm font-medium">{pt.label}</span>
                      </label>
                    ))}
                  </div>
                  {!!(editingProduct as Product).id && <p className="text-xs text-gray-400 mt-1">Không thể đổi loại sản phẩm sau khi đã tạo.</p>}
                </div>

                <div className="grid grid-cols-2 gap-4">
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-1">Tên sản phẩm <span className="text-red-500">*</span></label>
                    <input
                      required
                      type="text"
                      value={editingProduct.name || ''}
                      onChange={e => {
                        const newName = e.target.value;
                        setEditingProduct((prev) => {
                          const updated = { ...(prev || {}), name: newName };
                          // Auto-suggest slug khi tạo mới và chưa sửa slug thủ công.
                          if (!slugTouched && (updated as Product).productType === 'Doll') {
                            (updated as Product).slug = suggestSlug(newName);
                          }
                          return updated;
                        });
                      }}
                      className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none"
                    />
                  </div>
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-1">Khu vực <span className="text-red-500">*</span></label>
                    <input required type="text" value={editingProduct.region || ''} onChange={e => setEditingProduct({...editingProduct, region: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" placeholder="VD: Hà Nội" />
                  </div>
                </div>

                <div className="grid grid-cols-3 gap-4">
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-1">
                      Giá (VNĐ)
                      <span className="ml-1 text-xs text-gray-400 font-normal" title="Để trống = hiện 'Liên hệ để biết giá'">
                        <HelpCircle size={10} className="inline" />
                      </span>
                    </label>
                    <input type="text" value={editingProduct.price || ''} onChange={e => setEditingProduct({...editingProduct, price: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" placeholder="VD: ₫850,000" />
                    <p className="text-[11px] text-gray-400 mt-0.5">Để trống = hiện &ldquo;Liên hệ để biết giá&rdquo;</p>
                  </div>
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-1">Chất liệu (EN)</label>
                    <input type="text" value={editingProduct.material || ''} onChange={e => setEditingProduct({...editingProduct, material: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" />
                  </div>
                  <div>
                    <label className="block text-sm font-semibold text-gray-700 mb-1">Mã SKU</label>
                    <input type="text" value={editingProduct.sku || ''} onChange={e => setEditingProduct({...editingProduct, sku: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" placeholder="VD: SKU-HN-001" />
                  </div>
                </div>

                <div>
                  <label className="block text-sm font-semibold text-gray-700 mb-1">Mô tả ngắn (EN)</label>
                  <textarea rows={2} value={editingProduct.description || ''} onChange={e => setEditingProduct({...editingProduct, description: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none resize-none" />
                </div>

                <div className="bg-gray-50 border border-gray-200 rounded p-4">
                  <label className="block text-sm font-semibold text-gray-700 mb-2">Hình ảnh đại diện (ảnh bìa)</label>
                  <FileDropzone
                    uploadUrl="/admin/upload-product-image"
                    accept={{ 'image/*': ['.png', '.jpg', '.jpeg', '.webp'] }}
                    maxSizeMB={5}
                    label="Kéo thả hoặc click để chọn ảnh"
                    onSuccess={(url) => setUploadedUrl(url)}
                  />
                  {(uploadedUrl || editingProduct.imageUrl) && (
                    <div className="mt-3 flex items-center gap-3 bg-white border border-gray-200 p-2 rounded">
                      <img src={uploadedUrl || editingProduct.imageUrl} alt="Preview" className="w-12 h-12 rounded object-cover" />
                      <div className="text-xs text-blue-600 truncate flex-1 underline"><a href={uploadedUrl || editingProduct.imageUrl} target="_blank">{uploadedUrl || editingProduct.imageUrl}</a></div>
                      <button type="button" onClick={() => setUploadedUrl('')} className="p-1 hover:bg-red-50 text-red-500 rounded"><X size={16}/></button>
                    </div>
                  )}
                </div>

                <label className="flex items-start gap-3 cursor-pointer p-3 border border-gray-200 rounded hover:bg-gray-50 transition-colors">
                  <div className="pt-0.5">
                    <input type="checkbox" checked={editingProduct.isHighlight || false} onChange={e => setEditingProduct({...editingProduct, isHighlight: e.target.checked})} className="w-4 h-4 text-blue-600 rounded focus:ring-blue-500" />
                  </div>
                  <div>
                    <div className="font-semibold text-sm text-gray-800">Sản phẩm Nổi bật</div>
                    <div className="text-xs text-gray-500 mt-0.5">Hiển thị ưu tiên trên ứng dụng di động / User Collection</div>
                  </div>
                </label>

                {/* ==== Trang chi tiết búp bê (chỉ Doll) ==== */}
                {editingProduct.productType === 'Doll' && (
                  <div className="border-t-2 border-indigo-200 pt-4 mt-4 space-y-4">
                    <h3 className="text-sm font-bold text-indigo-900 uppercase tracking-wide">Trang chi tiết búp bê</h3>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">
                          Slug
                          <span className="ml-1 text-xs text-gray-400 font-normal">(URL: /collections/&lt;slug&gt;)</span>
                        </label>
                        <input
                          type="text"
                          value={editingProduct.slug || ''}
                          onChange={e => {
                            setSlugTouched(true);
                            setEditingProduct({...editingProduct, slug: e.target.value});
                          }}
                          className="w-full border border-gray-300 rounded px-3 py-2 text-sm font-mono focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none"
                          placeholder="nang-tam"
                        />
                        <p className="text-[11px] text-gray-400 mt-0.5">Chữ thường, số, gạch nối. Tối đa 80 ký tự.</p>
                      </div>
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Tên tiếng Việt</label>
                        <input type="text" value={editingProduct.nameVi || ''} onChange={e => setEditingProduct({...editingProduct, nameVi: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" />
                      </div>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Phụ đề EN</label>
                        <input type="text" value={editingProduct.subtitleEn || ''} onChange={e => setEditingProduct({...editingProduct, subtitleEn: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" />
                      </div>
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Phụ đề VI</label>
                        <input type="text" value={editingProduct.subtitleVi || ''} onChange={e => setEditingProduct({...editingProduct, subtitleVi: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" />
                      </div>
                    </div>

                    <div>
                      <label className="block text-sm font-semibold text-gray-700 mb-1">Mô tả ngắn VI</label>
                      <textarea rows={2} value={editingProduct.descriptionVi || ''} onChange={e => setEditingProduct({...editingProduct, descriptionVi: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none resize-none" />
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Câu chuyện EN</label>
                        <textarea rows={4} value={editingProduct.storyEn || ''} onChange={e => setEditingProduct({...editingProduct, storyEn: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none resize-none" />
                      </div>
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Câu chuyện VI</label>
                        <textarea rows={4} value={editingProduct.storyVi || ''} onChange={e => setEditingProduct({...editingProduct, storyVi: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none resize-none" />
                      </div>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Chất liệu VI</label>
                        <input type="text" value={editingProduct.materialVi || ''} onChange={e => setEditingProduct({...editingProduct, materialVi: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" />
                      </div>
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Chữ trên con dấu (≤24)</label>
                        <input type="text" maxLength={24} value={editingProduct.stampText || ''} onChange={e => setEditingProduct({...editingProduct, stampText: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" placeholder="VD: QUAN HỌ" />
                      </div>
                    </div>

                    {/* P03a — Model 3D: 1 Product ↔ 1 Character (1 model). */}
                    <div>
                      <label className="block text-sm font-semibold text-gray-700 mb-1">
                        Model 3D (Character)
                        <span className="ml-2 text-xs text-gray-400 font-normal">dùng cho chat assistant 3D</span>
                      </label>
                      <select
                        value={editingProduct.modelId || ''}
                        onChange={e => setEditingProduct({ ...editingProduct, modelId: e.target.value || null })}
                        className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none"
                      >
                        <option value="">— Chưa gán model —</option>
                        {characterOptions.map((c) => (
                          <option key={c.id} value={c.id}>
                            {c.name}{c.modelUrl ? ` (${c.modelUrl})` : ''}
                          </option>
                        ))}
                      </select>
                      <p className="text-[11px] text-gray-400 mt-0.5">Quản lý / tạo mới Character ở menu <a href="/admin/characters" className="text-blue-600 hover:underline">Characters</a>.</p>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Chiều cao (cm)</label>
                        <input type="number" step="0.1" min="1" max="200" value={editingProduct.heightCm ?? ''} onChange={e => setEditingProduct({...editingProduct, heightCm: e.target.value === '' ? null : Number(e.target.value)})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" />
                      </div>
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Cân nặng (g)</label>
                        <input type="number" min="1" max="5000" value={editingProduct.weightGrams ?? ''} onChange={e => setEditingProduct({...editingProduct, weightGrams: e.target.value === '' ? null : Number(e.target.value)})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none" />
                      </div>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Bảo quản EN</label>
                        <textarea rows={2} value={editingProduct.careEn || ''} onChange={e => setEditingProduct({...editingProduct, careEn: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none resize-none" />
                      </div>
                      <div>
                        <label className="block text-sm font-semibold text-gray-700 mb-1">Bảo quản VI</label>
                        <textarea rows={2} value={editingProduct.careVi || ''} onChange={e => setEditingProduct({...editingProduct, careVi: e.target.value})} className="w-full border border-gray-300 rounded px-3 py-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-500 outline-none resize-none" />
                      </div>
                    </div>

                    {/* Trang phục */}
                    <div className="grid grid-cols-2 gap-4">
                      <OutfitEditor
                        label="Trang phục (ghi chú EN)"
                        rows={editingProduct.outfitEn || []}
                        onChange={(rows) => setEditingProduct({ ...editingProduct, outfitEn: rows })}
                      />
                      <OutfitEditor
                        label="Trang phục (ghi chú VI)"
                        rows={editingProduct.outfitVi || []}
                        onChange={(rows) => setEditingProduct({ ...editingProduct, outfitVi: rows })}
                      />
                    </div>

                    {/* Phụ kiện */}
                    <AccessoryEditor
                      rows={editingProduct.accessories || []}
                      onChange={(rows) => setEditingProduct({ ...editingProduct, accessories: rows })}
                    />
                  </div>
                )}

                {/* Bộ ảnh — chỉ khi sửa Doll đã có id */}
                {isEditingDoll && editingProductId && (
                  <div className="border-t-2 border-indigo-200 pt-4 mt-4">
                    <ProductImagesManager
                      productId={editingProductId}
                      images={editingProduct.images || []}
                      onChange={(images) => setEditingProduct({ ...editingProduct, images })}
                      onUploadUrl={async () => ''}
                    />
                  </div>
                )}
              </form>
            </div>

            <div className="p-4 border-t border-gray-200 bg-gray-50 flex justify-end gap-2 sticky bottom-0 z-10 rounded-b">
              <button onClick={() => { setEditingProduct(null); setFullProduct(null); }} className="px-4 py-1.5 text-sm font-medium border border-gray-300 bg-white rounded hover:bg-gray-50 text-gray-700 transition-colors">Đóng</button>
              <button form="productForm" type="submit" className="bg-blue-600 hover:bg-blue-700 text-white px-4 py-1.5 text-sm rounded font-medium transition-colors shadow-sm">
                Lưu Sản Phẩm
              </button>
            </div>
          </div>
        </div>
      )}
      {/* Modal Confirm Delete */}
      {deleteConfirmId && (
        <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-[60] p-4 backdrop-blur-sm animate-fadeIn">
          <div className="bg-white rounded-xl shadow-2xl max-w-sm w-full p-6 text-center transform transition-all scale-100">
            <div className="w-16 h-16 bg-red-100 rounded-full flex items-center justify-center mx-auto mb-4">
              <Trash2 className="w-8 h-8 text-red-600" />
            </div>
            <h3 className="text-xl font-bold text-gray-800 mb-2">Xóa sản phẩm</h3>
            <p className="text-gray-500 mb-6 text-sm">
              Bạn có chắc chắn muốn xóa sản phẩm này? Thao tác này không thể hoàn tác.
            </p>
            <div className="flex gap-3 justify-center">
              <button
                onClick={() => setDeleteConfirmId(null)}
                className="px-6 py-2.5 rounded-full font-semibold text-gray-600 bg-gray-100 hover:bg-gray-200 transition-colors flex-1"
              >
                Huỷ bỏ
              </button>
              <button
                onClick={confirmDelete}
                className="px-6 py-2.5 rounded-full font-semibold text-white bg-red-600 hover:bg-red-700 transition-colors shadow-md hover:shadow-lg flex-1"
              >
                Xoá ngay
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

function OutfitEditor({ label, rows, onChange }: { label: string; rows: OutfitRow[]; onChange: (rows: OutfitRow[]) => void }) {
  const addRow = () => onChange([...rows, { name: '', note: '' }]);
  const updateRow = (idx: number, patch: Partial<OutfitRow>) => {
    const next = [...rows];
    next[idx] = { ...next[idx], ...patch };
    onChange(next);
  };
  const removeRow = (idx: number) => onChange(rows.filter((_, i) => i !== idx));
  return (
    <div>
      <label className="block text-sm font-semibold text-gray-700 mb-1">{label}</label>
      <div className="space-y-2">
        {rows.length === 0 && (
          <p className="text-xs text-gray-400 italic">Chưa có món nào. Bấm &ldquo;Thêm món&rdquo; bên dưới.</p>
        )}
        {rows.map((r, idx) => (
          <div key={idx} className="flex gap-2 items-start">
            <input
              type="text"
              value={r.name || ''}
              onChange={(e) => updateRow(idx, { name: e.target.value })}
              placeholder="Tên (VD: Nón quai thao)"
              className="flex-1 border border-gray-300 rounded px-2 py-1.5 text-sm"
            />
            <input
              type="text"
              value={r.note || ''}
              onChange={(e) => updateRow(idx, { note: e.target.value })}
              placeholder="Ghi chú (tuỳ chọn)"
              className="flex-1 border border-gray-300 rounded px-2 py-1.5 text-sm"
            />
            <button
              type="button"
              onClick={() => removeRow(idx)}
              className="p-1.5 text-red-500 hover:bg-red-50 rounded"
              title="Xoá"
            >
              <X size={14} />
            </button>
          </div>
        ))}
        <button
          type="button"
          onClick={addRow}
          className="text-xs text-blue-600 hover:underline flex items-center gap-1"
        >
          <Plus size={12} /> Thêm món
        </button>
      </div>
    </div>
  );
}

function AccessoryEditor({ rows, onChange }: { rows: AccessoryText[]; onChange: (rows: AccessoryText[]) => void }) {
  const addRow = () => onChange([...rows, { en: '', vi: '' }]);
  const updateRow = (idx: number, patch: Partial<AccessoryText>) => {
    const next = [...rows];
    next[idx] = { ...next[idx], ...patch };
    onChange(next);
  };
  const removeRow = (idx: number) => onChange(rows.filter((_, i) => i !== idx));
  return (
    <div>
      <label className="block text-sm font-semibold text-gray-700 mb-1">Phụ kiện trong hộp</label>
      <div className="space-y-2">
        {rows.length === 0 && (
          <p className="text-xs text-gray-400 italic">Chưa có phụ kiện nào.</p>
        )}
        {rows.map((r, idx) => (
          <div key={idx} className="flex gap-2 items-start">
            <input
              type="text"
              value={r.en || ''}
              onChange={(e) => updateRow(idx, { en: e.target.value })}
              placeholder="EN (VD: Crocheted lotus)"
              className="flex-1 border border-gray-300 rounded px-2 py-1.5 text-sm"
            />
            <input
              type="text"
              value={r.vi || ''}
              onChange={(e) => updateRow(idx, { vi: e.target.value })}
              placeholder="VI (VD: Hoa sen móc len)"
              className="flex-1 border border-gray-300 rounded px-2 py-1.5 text-sm"
            />
            <button
              type="button"
              onClick={() => removeRow(idx)}
              className="p-1.5 text-red-500 hover:bg-red-50 rounded"
              title="Xoá"
            >
              <X size={14} />
            </button>
          </div>
        ))}
        <button
          type="button"
          onClick={addRow}
          className="text-xs text-blue-600 hover:underline flex items-center gap-1"
        >
          <Plus size={12} /> Thêm phụ kiện
        </button>
      </div>
    </div>
  );
}