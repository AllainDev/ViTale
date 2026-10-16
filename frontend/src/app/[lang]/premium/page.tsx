import { screenMetadata } from '../meta';

// V4-18: Premium (mua PayPal / chuyển khoản QR) — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'premium');
}

export default function Page() {
  return null;
}
