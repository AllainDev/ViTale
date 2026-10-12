import { screenMetadata } from './meta';
import { tr } from '../../lib/i18n';
import type { Lang } from '../../lib/routes';

// V3-06: Trợ lý 3D Nàng Tấm (màn gốc) — khung 3D do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'assistant');
}

/** Trang Nàng Tấm chỉ có giao diện chat; h1 ẩn (chỉ trình đọc màn hình / máy tìm kiếm) để trang vẫn có tiêu đề trong HTML tĩnh. */
export default async function Page({ params }: { params: Promise<{ lang: string }> }) {
  const { lang: raw } = await params;
  const lang: Lang = raw === 'vi' ? 'vi' : 'en';
  return <h1 className="sr-only">{tr(lang).seo.intro.title}</h1>;
}
