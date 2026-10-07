import { screenMetadata } from '../meta';

// V3-06: Hồ sơ — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'profile');
}

export default function Page() {
  return null;
}
