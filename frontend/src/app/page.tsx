import type { Metadata } from 'next';
import { Suspense } from 'react';
import CanvasWrapper from '../components/CanvasWrapper';

export const metadata: Metadata = {
  title: 'ViTale — Hành trình Văn hoá Việt',
  description: 'Khám phá văn hoá Hà Nội qua bộ sưu tập búp bê dân tộc và nhân vật 3D AI.',
};

function SceneFallback() {
  return (
    <div
      role="status"
      aria-live="polite"
      className="flex min-h-screen w-full flex-col items-center justify-center gap-4 bg-[#f5f3ef]"
    >
      <div
        className="h-10 w-10 animate-spin rounded-full border-2 border-[#c9a76d] border-t-transparent"
        aria-hidden="true"
      />
      <p className="text-sm text-[#0f3a2c]">Đang tải trải nghiệm 3D…</p>
    </div>
  );
}

export default function Home() {
  return (
    <main>
      <Suspense fallback={<SceneFallback />}>
        <CanvasWrapper />
      </Suspense>
    </main>
  );
}
