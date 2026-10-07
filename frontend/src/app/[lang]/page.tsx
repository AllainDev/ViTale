import { screenMetadata } from './meta';

// V3-06: Trợ lý 3D Nàng Tấm (màn gốc) — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'assistant');
}

export default function Page() {
  return null;
}
