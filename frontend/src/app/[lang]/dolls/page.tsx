import { screenMetadata } from '../meta';

// V3-06: Búp bê / chi tiết (?doll=slug) — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'collections');
}

export default function Page() {
  return null;
}
