import { screenMetadata } from '../meta';

// V3-06: Khám phá (trang hành trình) — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'home');
}

export default function Page() {
  return null;
}
