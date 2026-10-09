'use client';

import { useState } from 'react';
import {
  ACCESSORY_ZONES,
  ALL_ACCESSORY_KEYS,
  getAccessoryDisplay,
  type AccessoryKey,
} from '@/lib/accessoryStories';

interface AccessoryHotZonesProps {
  /** Ngôn ngữ hiện tại — chọn label VI/EN cho aria + tooltip. */
  language: 'vi' | 'en' | string;
  /** Tap handler từ parent — đã check isStreaming quota. */
  onTap: (key: AccessoryKey) => void;
  /** Bật/tắt hot-zones (mặc định true). False khi assistant locked. */
  enabled?: boolean;
  /**
   * V-32.9b: bật pulse animation cho dot sau khoảng idle. False khi:
   * <list type="bullet">
   *   <item>User đã dismiss (localStorage vitale.accessoryHint.dismissedAt còn trong 30 ngày).</item>
   *   <item>User đang streaming (chat locked — không cần discover).</item>
   * </list>
   * Dot vẫn hiện nhỏ-subtle dù showHints=false (V-32.9d) — chỉ pulse khi showHints=true.
   */
  showHints?: boolean;
}

/**
 * V-32.9 — Tap-on-3D-accessory overlay.
 *
 * <para>V-32.9d redesign: thay vì ring đen dashed dễ gây rối, mỗi zone là một
 * <c>button</c> trong suốt với một chấm vàng nhạt (CSS pseudo-element) ngay tâm.
 * Click area lớn (60-90px) nhưng visual chỉ là dot nhỏ 12px — subtle, không
 * gây nhiễu.</para>
 *
 * <para>Khi <c>showHints=true</c> (sau 30s idle chưa dismiss), dot pulse để thu
 * hút. Khi tắt, dot vẫn hiện tĩnh lặng — người dùng quen thấy mà không phải
 * lo "ghét decorations".</para>
 *
 * <para>Tại sao dùng overlay 3D thay vì mesh-anchor: model <c>nangtam.glb</c>
 * hiện không có sub-mesh Hat/Ao/Belt (chỉ Head/Neck/face morph). Screen-space
 * zone đủ UX "tap on accessory" + zero asset-edit cost. Khi cần anchor theo
 * mesh thật, layer này có thể được thay bằng <c>AvatarRenderer</c> raycast
 * (chưa ưu tiên).</para>
 */
export function AccessoryHotZones({
  language,
  onTap,
  enabled = true,
  showHints = false,
}: AccessoryHotZonesProps) {
  // Phản hồi nhịp tap với 1 animation scale nhỏ (160ms) trước khi nhường cho handler.
  const [activeRipple, setActiveRipple] = useState<AccessoryKey | null>(null);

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
      data-hint-active={showHints ? 'true' : 'false'}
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
            data-hint-active={showHints ? 'true' : 'false'}
            data-tapped={isActive ? 'true' : 'false'}
            aria-label={label}
            title={label}
            onPointerDown={handleActivate(key)}
            onClick={handleActivate(key)}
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
    </div>
  );
}
