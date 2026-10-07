import { screenMetadata } from '../meta';

// V3-06: Đăng nhập (?returnTo=) — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'auth');
}

export default function Page() {
  return null;
}
