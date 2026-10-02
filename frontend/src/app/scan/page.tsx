import type { Metadata } from 'next';
import { Suspense } from 'react';
import ScanClient from './ScanClient';

export const metadata: Metadata = { robots: { index: false, follow: false }, title: 'ViTale' };

/** V11: đích của QR trên thiệp búp bê — …/scan#t=VID-… */
export default function ScanPage() {
  return (
    <Suspense>
      <ScanClient />
    </Suspense>
  );
}
