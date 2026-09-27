import type { Metadata } from 'next';
import { Suspense } from 'react';
import CanvasWrapper from '../components/CanvasWrapper';
import { SceneFallback } from '../components/site/SceneFallback';

export const metadata: Metadata = {
  // Metadata tĩnh theo ngôn ngữ mặc định (tiếng Anh) — DESIGN-BRIEF / TASK-R06
  title: "ViTale — Handmade dolls of Vietnam's peoples",
  description: 'Wool dolls in traditional dress, handmade in Hanoi. Scan the tag to hear her story.',
};

export default function Home() {
  return (
    <main>
      <Suspense fallback={<SceneFallback />}>
        <CanvasWrapper />
      </Suspense>
    </main>
  );
}
