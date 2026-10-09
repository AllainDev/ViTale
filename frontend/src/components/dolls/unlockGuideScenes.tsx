/**
 * V3-14: 4 cảnh vẽ nét (viewBox 320×240, nét 1.5, màu theo token, không gradient).
 * Markup ở TRẠNG THÁI CUỐI của mỗi cảnh (dùng thẳng cho bản tĩnh khi giảm chuyển động);
 * UnlockGuide dùng GSAP `fromTo` từ trạng thái đầu. Phần chuyển động có `data-part`.
 */
const S = { fill: 'none', stroke: 'currentColor', strokeWidth: 1.5, strokeLinecap: 'round' as const, strokeLinejoin: 'round' as const };

function Qr({ x, y, size }: { x: number; y: number; size: number }) {
  const c = size / 5;
  const cells = [[0, 0], [1, 0], [0, 1], [3, 0], [4, 0], [4, 1], [0, 3], [0, 4], [1, 4], [2, 2], [3, 3], [4, 4], [2, 4], [4, 2]];
  return (
    <g>
      {cells.map(([i, j]) => <rect key={`${i}-${j}`} x={x + i * c} y={y + j * c} width={c - 0.6} height={c - 0.6} fill="currentColor" />)}
    </g>
  );
}

function Box() {
  return (
    <g>
      <path {...S} d="M90 120 L230 120 L230 200 L90 200 Z" />
      <path {...S} d="M150 120 L150 200 M170 120 L170 200" className="text-hong-sen" stroke="currentColor" />
    </g>
  );
}

/** (1) Nắp hộp mở. */
export function SceneBox() {
  return (
    <g data-scene="0">
      <Box />
      <g data-part="lid" transform="translate(0 -10) rotate(-28 84 120)">
        <path {...S} d="M84 108 L236 108 L236 120 L84 120 Z" />
        <path {...S} d="M150 108 Q140 92 128 100 Q140 108 160 108 Q180 108 192 100 Q180 92 170 108" className="text-hong-sen" stroke="currentColor" />
      </g>
    </g>
  );
}

/** (2) Thẻ câu chuyện trượt lên, lật mặt sau có QR. */
export function SceneCard() {
  return (
    <g data-scene="1">
      <Box />
      <g data-part="card">
        <g data-part="card-front" style={{ opacity: 0 }}>
          <rect {...S} x={124} y={40} width={72} height={96} rx={4} fill="var(--color-giay-vang)" />
          <path {...S} d="M138 60 H182 M138 72 H182 M138 84 H170" />
        </g>
        <g data-part="card-back">
          <rect {...S} x={124} y={40} width={72} height={96} rx={4} fill="var(--color-giay-vang)" />
          <Qr x={140} y={62} size={40} />
          <path {...S} d="M140 118 H180" />
        </g>
      </g>
    </g>
  );
}

/** (3) Điện thoại tiến tới, vạch quét chạy, khung QR nháy. */
export function ScenePhone() {
  return (
    <g data-scene="2">
      <rect {...S} x={60} y={60} width={72} height={96} rx={4} fill="var(--color-giay-vang)" />
      <Qr x={76} y={82} size={40} />
      <g data-part="phone">
        <rect {...S} x={170} y={36} width={92} height={168} rx={14} fill="var(--color-kem)" />
        <path {...S} d="M204 48 H228" />
        <path {...S} d="M190 88 h-6 v-6 M242 88 h6 v-6 M190 152 h-6 v6 M242 152 h6 v6" transform="translate(0 -4)" data-part="frame" className="text-hong-sen" stroke="currentColor" />
        <path {...S} d="M188 116 H244" data-part="scanline" className="text-hong-sen" stroke="currentColor" />
      </g>
    </g>
  );
}

/** (4) Màn hình điện thoại hiện bóng Nàng Tấm + ổ khoá bật mở. */
export function SceneUnlock() {
  return (
    <g data-scene="3">
      <rect {...S} x={114} y={20} width={92} height={200} rx={14} fill="var(--color-kem)" />
      <g data-part="tam">
        <circle {...S} cx={160} cy={78} r={14} />
        <path {...S} d="M146 70 Q160 50 174 70" />
        <path {...S} d="M150 94 L140 160 H180 L170 94 Z" className="text-hong-sen" stroke="currentColor" />
      </g>
      <g data-part="lock" transform="translate(0 0)">
        <rect {...S} x={148} y={178} width={24} height={20} rx={3} className="text-vang-nghe" stroke="currentColor" />
        <path {...S} data-part="shackle" d="M153 178 v-8 a7 7 0 0 1 14 0" transform="translate(0 -5) rotate(-25 153 178)" className="text-vang-nghe" stroke="currentColor" />
      </g>
    </g>
  );
}

export const SCENES = [SceneBox, SceneCard, ScenePhone, SceneUnlock];
