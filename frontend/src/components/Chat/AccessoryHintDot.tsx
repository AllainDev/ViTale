'use client';

import type { CSSProperties } from 'react';
import type { AccessoryZoneLayout } from '@/lib/accessoryStories';

interface AccessoryHintDotProps {
  /** Anchor coords từ ACCESSORY_ZONES — đặt dot ngay tâm zone. */
  zone: AccessoryZoneLayout;
  /** Test id tuỳ chọn — mặc định `accessory-hint-dot-<key>`. */
  testId?: string;
}

/**
 * V-32.9b — Inactivity hint dot, overlays ở tâm mỗi hot-zone.
 *
 * <para>Là dot nhỏ (mặc định 14px) với pulse glow CSS, hiện khi user idle ≥ 30s
 * và chưa dismiss. <c>pointer-events: none</c> để không chặn click vào button
 * hot-zone phía dưới — dot chỉ là "cái cớ" thị giác nhắc user rằng zone có thể
 * tương tác.</para>
 *
 * <para>Đặt cùng <c>top% / left%</c> với zone (đã center bằng translate -50%)
 * nhưng z-index cao hơn để nổi lên trên ring dashed. Khi disable reduced-motion
 * (CSS), animation bị thay bằng static glow nhẹ (vẫn thấy dot, không nhấp nháy).</para>
 */
export function AccessoryHintDot({ zone, testId }: AccessoryHintDotProps) {
  const style: CSSProperties = {
    top: `${zone.topPct}%`,
    left: `${zone.leftPct}%`,
    width: '14px',
    height: '14px',
    zIndex: 3, // > zone z-index 2 để nổi lên trên dashed ring
  };
  return (
    <span
      className="accessory-hint-dot"
      data-testid={testId ?? 'accessory-hint-dot'}
      aria-hidden="true"
      style={style}
    />
  );
}
