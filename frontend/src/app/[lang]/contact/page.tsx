import { screenMetadata } from '../meta';

// V3-06: Liên hệ — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'contact');
}

export default function Page() {
  return null;
}
