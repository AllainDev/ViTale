'use client';

import { useEffect, useState } from 'react';
import dynamic from 'next/dynamic';

// three.js chỉ chạy trên trình duyệt.
const AvatarRenderer = dynamic(() => import('@/components/AvatarRenderer'), { ssr: false });

interface Props {
  modelUrl: string;
  modelScale: number;
  modelPositionY: number;
}

/** Xem trước model 3D với tỉ lệ / độ cao đang chỉnh; nút "Thử nói" chạy hoạt ảnh nói 3 giây. */
export default function ModelPreview({ modelUrl, modelScale, modelPositionY }: Props) {
  const [talking, setTalking] = useState(false);

  useEffect(() => {
    if (!talking) return;
    const t = setTimeout(() => setTalking(false), 3000);
    return () => clearTimeout(t);
  }, [talking]);

  return (
    <div className="relative w-full max-w-[360px] h-[480px] rounded-xl bg-gradient-to-b from-pink-50 to-amber-50 overflow-hidden border border-gray-200">
      <AvatarRenderer
        key={modelUrl}
        modelUrl={modelUrl}
        modelScale={modelScale}
        modelPositionY={modelPositionY}
        lipsSyncEngine={null}
        animationTag={talking ? 'talking' : 'idle'}
      />
      <button
        type="button"
        onClick={() => setTalking(true)}
        disabled={talking}
        className="absolute bottom-3 left-1/2 -translate-x-1/2 rounded-full bg-white/90 px-4 py-1.5 text-sm font-medium text-gray-800 shadow disabled:opacity-60"
      >
        {talking ? 'Đang nói…' : 'Thử nói'}
      </button>
    </div>
  );
}
