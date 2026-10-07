import { screenMetadata } from '../meta';

// V3-06: Hộ chiếu số — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'passport');
}

export default function Page() {
  return null;
}
