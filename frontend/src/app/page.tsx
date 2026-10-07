import type { Metadata } from 'next';
import RootRedirect from '../components/site/RootRedirect';

export const metadata: Metadata = {
  // Metadata tĩnh theo ngôn ngữ mặc định (tiếng Anh) — DESIGN-BRIEF / TASK-R06
  title: "ViTale — Handmade dolls of Vietnam's peoples",
  description: 'Wool dolls in traditional dress, handmade in Hanoi. Scan the tag to hear her story.',
};

/** V3-06: gốc chỉ chuyển hướng sang /{lang} — site khách nằm ở app/[lang]. */
export default function Home() {
  return <RootRedirect />;
}
