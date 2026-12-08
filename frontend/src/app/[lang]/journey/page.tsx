import { screenMetadata } from '../meta';

// Hành trình bốn mùa — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'journey');
}

export default function Page() {
  return null;
}
