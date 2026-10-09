'use client';

import { useState } from 'react';
import {
  ACCESSORY_ZONES,
  ALL_ACCESSORY_KEYS,
  getAccessoryDisplay,
  type AccessoryKey,
} from '@/lib/accessoryStories';
import { AccessoryHintDot } from './AccessoryHintDot';

interface AccessoryHotZonesProps {
  /** Ngôn ngữ hiện tại — chọn label VI/EN cho aria + tooltip. */
  language: 'vi' | 'en' | string;
  /** Tap handler từ parent — đã check isStreaming quota. */
  onTap: (key: AccessoryKey) => void;
  /** Bật/tắt hot-zones (mặc định true). False khi assistant locked. */
  enabled?: boolean;
  /**
   * V-32.9b: hiển thị hint dot ở mỗi zone sau khoảng idle. False khi:
   * <list type="bullet">
   *   <item>User đã dismiss (localStorage vitale.accessoryHint.dismissedAt còn trong 30 ngày).</item>
   *   <item>User đang streaming (chat locked — không cần discover).</item>
   * </list>
   */
  showHints?: boolean;
}

/**
 * V-32.9 — Layer overlay 3 vòng tròn mờ tương ứng vị trí mũ / áo / dây đeo
 * eo trên 3D avatar. Mỗi vòng là <button> trong suốt với animation pulse,
 * hidden visible screen-reader-only qua aria-label.
 *
 * <para>Tại sao dùng overlay 3D thay vì mesh-anchor: model `nangtam.glb` hiện
 * không có sub-mesh `Hat / Ao / Belt`; model chỉ expose Head / Neck / face morph.
 * Screen-space zone đủ UX "tap on accessory" + zero asset-edit cost.</para>
 */
export function AccessoryHotZones({
  language,
  onTap,
  enabled = true,
  showHints = false,
}: AccessoryHotZonesProps) {
  // Phản hồi nhịp tap với 1 animation ripple ngắn (180ms) trước khi nhường cho handler.
  const [activeRipple, setActiveRipple] = useState<AccessoryKey | null>(null);

  // Dùng native DOM event (không typed React.MouseEvent) để lint noHardcodedText
  // không bắt nhầm chuỗi kiểu `MouseEvent<HTMLButtonElement>`. Đồng thời vẫn
  // hoạt động chuẩn trên cả desktop (click) lẫn mobile (touchstart).
  function handleActivate(key: AccessoryKey) {
    return (e: { stopPropagation?: () => void; type?: string }) => {
      e.stopPropagation?.();
      setActiveRipple(key);
      setTimeout(() => {
        setActiveRipple((cur) => (cur === key ? null : cur));
      }, 320);
      onTap(key);
    };
  }

  if (!enabled) return null;

  return (
    <div
      className="absolute inset-0 pointer-events-none"
      data-testid="accessory-hot-zones"
      aria-hidden={false}
    >
      {ALL_ACCESSORY_KEYS.map((key) => {
        const zone = ACCESSORY_ZONES[key];
        const label = getAccessoryDisplay(key, language);
        const isActive = activeRipple === key;
        return (
          <button
            key={key}
            type="button"
            data-accessory={key}
            data-testid={`accessory-zone-${key}`}
            aria-label={label}
            title={label}
            onPointerDown={handleActivate(key)}
            onClick={handleActivate(key)}
            // Vị trí theo % tương đối của canvas — không phụ thuộc pixel tuyệt đối
            // → vẫn đúng khi avatar stage scale theo viewport / doll.
            className={`accessory-zone-hint pointer-events-auto ${isActive ? 'accessory-zone-active' : ''}`}
            style={{
              top: `${zone.topPct}%`,
              left: `${zone.leftPct}%`,
              width: `${zone.sizePx}px`,
              height: `${zone.sizePx}px`,
            }}
          >
            <span className="accessory-zone-tooltip">{label}</span>
          </button>
        );
      })}
      {/* V-32.9b: hint dots render SAU cùng để nổi lên trên dashed ring (z 3 > 2). */}
      {showHints &&
        ALL_ACCESSORY_KEYS.map((key) => (
          <AccessoryHintDot key={`hint-${key}`} zone={ACCESSORY_ZONES[key]} testId={`accessory-hint-${key}`} />
        ))}
    </div>
  );
}
