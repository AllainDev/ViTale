/**
 * Vật thể trong từng cảnh của "Hành trình qua Việt Nam" (toạ độ sân khấu 1600×900).
 * Chỉ dùng hình Việt Nam có thật và vẽ giản lược: thuyền nan Tràng An, thuyền buồm
 * nâu Hạ Long, tháp Phước Duyên chùa Thiên Mụ (7 tầng bát giác), nhà phố tường vàng
 * mái ngói âm dương Hội An, đèn lồng lụa, hoa đăng, thuyền thúng và ghe có mắt miền Trung,
 * dừa nước, ghe chợ nổi có cây bẹo miền Tây.
 * Mỗi nhóm có data-prop để GSAP điều khiển; `visible` quyết định độ mờ khi vẽ tĩnh.
 */
import { createContext, useContext, type CSSProperties, type SVGProps } from 'react';
import { nightColor, scenesFor, terraceLines, linePath, terraceBandPath } from './journeyScenes';

/** Cảnh (chỉ số) mà mỗi vật thể xuất hiện. */
export const PROP_SCENES: Record<string, readonly number[]> = {
  terraces: [0],
  rice: [0],
  sampan: [1],
  pavilion: [1],
  junk: [2],
  thienmu: [3],
  hueBoat: [3],
  hoian: [4],
  lanterns: [4],
  hangLanterns: [4],
  floatLights: [4],
  lanternRefl: [4],
  glints: [5],
  moonTrangan: [1],
  moonHalong: [2],
  moonHue: [3],
  palms: [5],
  basket: [5],
  fishing: [5],
  coconuts: [6],
  nipa: [6],
  market: [6],
  pano: [7],
};

export const propVisible = (name: string, scene: number) => ((PROP_SCENES[name] ?? []).includes(scene) ? 1 : 0);

const vis = (name: string, scene: number): CSSProperties => ({ opacity: propVisible(name, scene) });

/** Bật bởi Landscape khi site ở chế độ tối: vật thể đổi sang màu dưới ánh trăng (đèn, cửa sổ, hoa đăng giữ màu sáng). */
export const NightContext = createContext(false);
const same = (hex: string) => hex;
const moonlit = (hex: string) => nightColor(hex, 0.85);
const useC = () => (useContext(NightContext) ? moonlit : same);

const LAMP = '#F0B35A';

/** Đèn thuyền ban đêm: đèn lồng nhỏ treo + quầng sáng + vệt phản chiếu dưới nước (toạ độ trong khung thuyền). */
function BoatLight({ x, y, reflY }: { x: number; y: number; reflY: number }) {
  if (!useContext(NightContext)) return null;
  return (
    <g aria-hidden="true">
      <g fill={LAMP} className="night-star">
        <rect x={x - 7} y={reflY + 2} width={14} height={2} rx={1} opacity={0.5} />
        <rect x={x - 5} y={reflY + 8} width={10} height={2} rx={1} opacity={0.35} />
        <rect x={x - 3} y={reflY + 14} width={6} height={1.6} rx={0.8} opacity={0.22} />
      </g>
      <circle cx={x} cy={y} r={30} fill="url(#jn-lantern-glow)" />
      <path d={`M${x} ${y - 13} L${x} ${y - 6}`} stroke="#3E2E24" strokeWidth={1} />
      <ellipse cx={x} cy={y} rx={4.5} ry={6} fill="#F2A548" />
    </g>
  );
}

/** Ô cửa / mái che thắp sáng ban đêm. */
function NightGlow(props: SVGProps<SVGRectElement>) {
  if (!useContext(NightContext)) return null;
  return <rect {...props} fill={LAMP} opacity={props.opacity ?? 0.85} aria-hidden="true" />;
}

/* ─────────── Hình dùng lại ─────────── */

/** Nón lá nhìn nghiêng: hình nón rộng, thấp. */
function NonLa({ x, y, w = 26 }: { x: number; y: number; w?: number }) {
  const c = useC();
  return <path d={`M${x - w / 2} ${y} Q${x} ${y - w * 0.62} ${x + w / 2} ${y} Z`} fill={c('#E8C96A')} stroke={c('#9E7F3A')} strokeWidth={1} />;
}

function Person({ x, y, scale = 1, hat = true }: { x: number; y: number; scale?: number; hat?: boolean }) {
  const c = useC();
  return (
    <g transform={`translate(${x} ${y}) scale(${scale})`}>
      <path d="M-5 0 L-6 -24 Q0 -30 6 -24 L5 0 Z" fill={c('#3E4A48')} />
      <circle cx={0} cy={-31} r={5} fill={c('#C79A74')} />
      {hat && <NonLa x={0} y={-31} w={24} />}
    </g>
  );
}

/** Đèn lồng lụa Hội An: thân tròn dẹt, nắp và chóp gỗ, tua. `lit` bật sáng. */
function Lantern({ x, y, color, s = 1, i }: { x: number; y: number; color: string; s?: number; i: number }) {
  const c = useC();
  return (
    <g transform={`translate(${x} ${y}) scale(${s})`} data-lantern={i}>
      <circle r={46} fill="url(#jn-lantern-glow)" data-glow="" opacity={0} />
      <rect x={-7} y={-24} width={14} height={5} rx={1.5} fill={c('#4A3526')} />
      <ellipse rx={15} ry={19} fill={c('#6E5B55')} />
      <ellipse rx={15} ry={19} fill={color} data-lit="" opacity={0} />
      <path d="M-15 0 Q0 5 15 0 M-13 -9 Q0 -5 13 -9 M-13 9 Q0 13 13 9" stroke={c('#00000022')} strokeWidth={1} fill="none" />
      <rect x={-6} y={18} width={12} height={4} rx={1.5} fill={c('#4A3526')} />
      <path d="M0 22 L0 34" stroke={color} strokeWidth={2} />
    </g>
  );
}

function CoconutPalm({ x, y, h = 190, lean = 30, s = 1, color = '#58684A' }: { x: number; y: number; h?: number; lean?: number; s?: number; color?: string }) {
  const c = useC();
  const tx = x + lean;
  const ty = y - h;
  return (
    <g data-sway="">
      <path d={`M${x} ${y} Q${x + lean * 0.2} ${y - h * 0.55} ${tx} ${ty}`} stroke={c('#7A6448')} strokeWidth={7 * s} fill="none" strokeLinecap="round" />
      <g stroke={c(color)} strokeWidth={9 * s} fill="none" strokeLinecap="round">
        <path d={`M${tx} ${ty} q-40 -18 -86 12`} />
        <path d={`M${tx} ${ty} q-26 -34 -64 -30`} />
        <path d={`M${tx} ${ty} q8 -40 -8 -64`} />
        <path d={`M${tx} ${ty} q36 -30 70 -22`} />
        <path d={`M${tx} ${ty} q44 -8 84 22`} />
        <path d={`M${tx} ${ty} q20 10 36 48`} />
      </g>
      <circle cx={tx - 4} cy={ty + 6} r={6 * s} fill={c('#8C7A3C')} />
      <circle cx={tx + 6} cy={ty + 8} r={6 * s} fill={c('#8C7A3C')} />
    </g>
  );
}

/* ─────────── Cảnh 01: ruộng bậc thang ─────────── */

function Terraces({ scene }: { scene: number }) {
  const c = useC();
  const lines = terraceLines(11);
  const bands = lines.slice(0, -1).map((l, k) => terraceBandPath(l, lines[k + 1]));
  return (
    <g data-prop="terraces" style={vis('terraces', scene)}>
      {bands.map((d, k) => (
        <path key={k} d={d} fill={c(k % 2 ? '#DDBB62' : '#E6C774')} opacity={0.9} />
      ))}
      {lines.map((l, k) => (
        <path key={k} d={linePath(l)} fill="none" stroke={c('#B08A36')} strokeWidth={1.6} opacity={0.75} />
      ))}
      {/* vài thửa còn nước phản chiếu trời */}
      <path d={terraceBandPath(lines[1].map((y) => y + 4), lines[2].map((y) => y - 6))} fill={c('#F4E6BE')} opacity={0.55} />
    </g>
  );
}

function RiceStalks({ scene }: { scene: number }) {
  const c = useC();
  const stalks = Array.from({ length: 26 }, (_, i) => {
    const x = i < 13 ? 10 + i * 26 : 1250 + (i - 13) * 28;
    const h = 90 + ((i * 37) % 60);
    const bend = ((i * 13) % 20) - 4;
    return { x, h, bend };
  });
  return (
    <g data-prop="rice" style={vis('rice', scene)}>
      <g data-sway="">
        {stalks.map(({ x, h, bend }, i) => (
          <g key={i}>
            <path d={`M${x} 905 Q${x + bend * 0.3} ${905 - h * 0.6} ${x + bend} ${905 - h}`} stroke={c('#9A7B2E')} strokeWidth={2.2} fill="none" />
            <path d={`M${x + bend} ${905 - h} q10 6 14 24`} stroke={c('#C99E3E')} strokeWidth={5} strokeLinecap="round" fill="none" />
          </g>
        ))}
      </g>
    </g>
  );
}

/* ─────────── Cảnh 02: Tràng An ─────────── */

function Sampan({ scene }: { scene: number }) {
  const c = useC();
  return (
    <g data-prop="sampan" style={vis('sampan', scene)}>
      <g data-move=""><g transform="translate(300 716)">
        <ellipse cx={0} cy={16} rx={100} ry={6} fill={c('#00000014')} />
        <path d="M-98 -6 Q-84 10 -40 12 L52 12 Q88 10 100 -8 Q60 0 0 0 Q-60 0 -98 -6Z" fill={c('#5A4636')} />
        <path d="M-92 -4 Q-40 4 0 3 Q60 3 96 -6" stroke={c('#8C6E50')} strokeWidth={1.5} fill="none" />
        <Person x={66} y={2} />
        <path d="M70 -14 L96 14" stroke={c('#5A4636')} strokeWidth={2.5} />
        <Person x={-8} y={2} scale={0.85} />
        <Person x={-40} y={2} scale={0.85} hat={false} />
      </g></g>
    </g>
  );
}

function Pavilion({ scene }: { scene: number }) {
  const c = useC();
  const night = useContext(NightContext);
  // Đền nhỏ trên sườn núi bên sông: mái hai tầng, đầu đao cong.
  return (
    <g data-prop="pavilion" style={vis('pavilion', scene)}><g transform="translate(468 574)">
      <rect x={-34} y={-30} width={68} height={30} fill={c('#E7D7B2')} />
      <rect x={-8} y={-22} width={16} height={22} fill={c('#6B4A3A')} />
      <path d="M-50 -30 Q-46 -36 -40 -38 L40 -38 Q46 -36 50 -30 Q54 -26 58 -32 L52 -42 L-52 -42 L-58 -32 Q-54 -26 -50 -30Z" fill={c('#7C4E3C')} />
      <rect x={-24} y={-52} width={48} height={12} fill={c('#E7D7B2')} />
      <path d="M-34 -52 Q-30 -58 -24 -60 L24 -60 Q30 -58 34 -52 Q38 -48 42 -54 L36 -64 L-36 -64 L-42 -54 Q-38 -48 -34 -52Z" fill={c('#7C4E3C')} />
      <path d="M-4 -64 L0 -74 L4 -64Z" fill={c('#7C4E3C')} />
      {night && (
        <g aria-hidden="true">
          {/* đêm: đèn trong đền hắt ra cửa, hai đèn lồng dưới mái */}
          <circle cx={0} cy={-26} r={70} fill="url(#jn-lantern-glow)" opacity={0.55} />
          <rect x={-8} y={-22} width={16} height={22} fill="#F0B35A" opacity={0.9} />
          <rect x={-26} y={-22} width={8} height={10} fill="#F0B35A" opacity={0.6} />
          <rect x={18} y={-22} width={8} height={10} fill="#F0B35A" opacity={0.6} />
          {[-44, 44].map((x) => (
            <g key={x}>
              <circle cx={x} cy={-22} r={14} fill="url(#jn-lantern-glow)" />
              <path d={`M${x} -32 L${x} -28`} stroke="#3E2E24" strokeWidth={1} />
              <ellipse cx={x} cy={-22} rx={4.5} ry={6} fill="#E0703C" />
            </g>
          ))}
        </g>
      )}
    </g></g>
  );
}

/* ─────────── Cảnh 03: Hạ Long ─────────── */

function Junk({ scene }: { scene: number }) {
  const c = useC();
  // Thuyền buồm nâu cánh dơi: 3 buồm có nẹp tre.
  const sail = (x: number, h: number, w: number) => (
    <g>
      <path d={`M${x} 0 L${x} ${-h} Q${x + w * 0.9} ${-h * 0.92} ${x + w} ${-h * 0.35} L${x + w * 0.85} 0Z`} fill={c('#B86F50')} />
      {Array.from({ length: 5 }, (_, k) => (
        <path key={k} d={`M${x} ${-h * (0.18 + k * 0.17)} L${x + w * (0.92 - k * 0.02)} ${-h * (0.12 + k * 0.15)}`} stroke={c('#7E4631')} strokeWidth={1.4} />
      ))}
    </g>
  );
  return (
    <g data-prop="junk" style={vis('junk', scene)}>
      <g data-move=""><g transform="translate(760 640)">
        <ellipse cx={0} cy={14} rx={130} ry={7} fill={c('#00000014')} />
        <g transform="translate(0 -18)">
          {sail(-70, 150, 70)}
          {sail(-8, 175, 78)}
          {sail(56, 120, 56)}
        </g>
        <path d="M-120 -24 L-104 8 L96 8 Q122 4 132 -30 L100 -20 L-80 -20Z" fill={c('#6A4A34')} />
        <path d="M-112 -14 L118 -14" stroke={c('#E8C96A')} strokeWidth={2} />
        {[-62, -24, 14, 52].map((x) => <NightGlow key={x} x={x} y={-12} width={12} height={6} rx={1} />)}
        <BoatLight x={124} y={-46} reflY={12} />
        <BoatLight x={-112} y={-36} reflY={12} />
      </g></g>
    </g>
  );
}

/* ─────────── Cảnh 04: Huế ─────────── */

function ThienMu({ scene }: { scene: number }) {
  const c = useC();
  const night = useContext(NightContext);
  // Tháp Phước Duyên: 7 tầng bát giác thu nhỏ dần, mỗi tầng một diềm mái.
  const tiers = Array.from({ length: 7 }, (_, k) => {
    const w = 58 - k * 5.4;
    const h = 25 - k * 1.1;
    return { w, h };
  });
  let y = 0;
  return (
    <g data-prop="thienmu" style={vis('thienmu', scene)}><g transform="translate(720 660)">
      {night && <ellipse cx={30} cy={-80} rx={170} ry={130} fill="url(#jn-lantern-glow)" opacity={0.3} aria-hidden="true" />}
      <rect x={-54} y={-12} width={108} height={12} fill={c('#CDBB94')} />
      <g transform="translate(0 -12)">
        {tiers.map(({ w, h }, k) => {
          const top = y - h;
          const el = (
            <g key={k}>
              <rect x={-w / 2} y={top} width={w} height={h} fill={c('#D9A86A')} />
              <rect x={-w / 2 + w * 0.36} y={top + h * 0.28} width={w * 0.28} height={h * 0.55} rx={w * 0.14} fill={c('#7A5A40')} />
              <NightGlow x={-w / 2 + w * 0.36} y={top + h * 0.28} width={w * 0.28} height={h * 0.55} rx={w * 0.14} opacity={0.8} />
              <path d={`M${-w / 2 - 7} ${top + 3} L${w / 2 + 7} ${top + 3} L${w / 2 - 2} ${top - 4} L${-w / 2 + 2} ${top - 4}Z`} fill={c('#7A5A40')} />
            </g>
          );
          y = top - 4;
          return el;
        })}
        <path d={`M-3 ${y} L0 ${y - 22} L3 ${y}Z`} fill={c('#8A6A3E')} />
        <circle cx={0} cy={y - 8} r={3.5} fill={c('#8A6A3E')} />
      </g>
      {/* cổng tam quan thấp và hàng cây bên cạnh */}
      <g transform="translate(120 0)">
        <rect x={-40} y={-34} width={80} height={34} fill={c('#E3D2AA')} />
        <rect x={-10} y={-26} width={20} height={26} fill={c('#6B4A3A')} />
        <NightGlow x={-10} y={-26} width={20} height={26} />
        <path d="M-54 -34 Q-50 -40 -44 -42 L44 -42 Q50 -40 54 -34 Q58 -30 62 -36 L56 -46 L-56 -46 L-62 -36 Q-58 -30 -54 -34Z" fill={c('#7C4E3C')} />
      </g>
      <g fill={c('#6F8466')}>
        <circle cx={-110} cy={-40} r={34} />
        <circle cx={-80} cy={-60} r={26} />
        <circle cx={214} cy={-44} r={32} />
      </g>
    </g></g>
  );
}

function HueBoat({ scene }: { scene: number }) {
  const c = useC();
  return (
    <g data-prop="hueBoat" style={vis('hueBoat', scene)}>
      <g data-move=""><g transform="translate(1000 708)">
        <path d="M-70 -4 Q-60 8 -30 9 L40 9 Q64 7 72 -6 Q40 0 0 0 Q-40 0 -70 -4Z" fill={c('#5A4636')} />
        <path d="M-30 -2 Q0 -30 30 -2Z" fill={c('#8C6E50')} />
        <NightGlow x={-18} y={-10} width={36} height={8} rx={4} opacity={0.6} />
        <Person x={54} y={0} scale={0.8} />
        <BoatLight x={-58} y={-22} reflY={10} />
      </g></g>
    </g>
  );
}

/* ─────────── Cảnh 05: Hội An ─────────── */

const HOUSES = [
  { x: 60, w: 180, h: 128, wall: '#D8A844', two: false },
  { x: 244, w: 160, h: 150, wall: '#E2B652', two: true },
  { x: 408, w: 200, h: 120, wall: '#CF9D3F', two: false },
  { x: 612, w: 170, h: 158, wall: '#E0B24C', two: true },
  { x: 786, w: 190, h: 126, wall: '#D6A546', two: false },
  { x: 980, w: 160, h: 150, wall: '#E3B955', two: true },
  { x: 1144, w: 196, h: 122, wall: '#CFA044', two: false },
  { x: 1344, w: 170, h: 146, wall: '#DDB04E', two: true },
];
const LANTERN_COLORS = ['#C8553D', '#E0A43A', '#B83A72', '#D9763E', '#C8553D', '#E0A43A'];

function HoiAn({ scene }: { scene: number }) {
  const c = useC();
  const base = 704;
  return (
    <g data-prop="hoian" style={vis('hoian', scene)}>
      {HOUSES.map((h, i) => {
        const top = base - h.h;
        return (
          <g key={i}>
            <rect x={h.x} y={top} width={h.w} height={h.h} fill={c(h.wall)} />
            <rect x={h.x} y={top} width={h.w} height={h.h} fill={c('#2C2923')} opacity={0.12} data-dusk="" />
            {/* cửa gỗ, ô cửa sổ */}
            <rect x={h.x + h.w * 0.12} y={base - 58} width={h.w * 0.34} height={58} fill={c('#5B3A2E')} />
            <rect x={h.x + h.w * 0.58} y={base - 48} width={h.w * 0.26} height={30} fill={c('#5B3A2E')} />
            <rect x={h.x + h.w * 0.58} y={base - 48} width={h.w * 0.26} height={30} fill="#F0B35A" opacity={0} data-window="" />
            {h.two && (
              <>
                <rect x={h.x + h.w * 0.2} y={top + 26} width={h.w * 0.6} height={30} fill={c('#6A4234')} />
                <rect x={h.x + h.w * 0.2} y={top + 26} width={h.w * 0.6} height={30} fill="#F0B35A" opacity={0} data-window="" />
                <path d={`M${h.x - 6} ${top + 66} L${h.x + h.w + 6} ${top + 66} L${h.x + h.w - 4} ${top + 56} L${h.x + 4} ${top + 56}Z`} fill={c('#6B4A3C')} />
              </>
            )}
            {/* mái ngói âm dương */}
            <path d={`M${h.x - 12} ${top + 4} L${h.x + h.w + 12} ${top + 4} L${h.x + h.w - 14} ${top - 30} L${h.x + 14} ${top - 30}Z`} fill={c('#6B4A3C')} />
            {Array.from({ length: Math.floor(h.w / 14) }, (_, k) => (
              <path key={k} d={`M${h.x + 10 + k * 14} ${top + 3} L${h.x + 20 + k * 13.2} ${top - 29}`} stroke={c('#4E342A')} strokeWidth={1.2} />
            ))}
            <rect x={h.x + 10} y={top - 33} width={h.w - 20} height={4} fill={c('#4E342A')} />
          </g>
        );
      })}
    </g>
  );
}

/** Đèn lồng dưới hiên nhà (thắp lần lượt). */
function EaveLanterns({ scene }: { scene: number }) {
  const c = useC();
  const spots = HOUSES.flatMap((h, i) => [
    { x: h.x + h.w * 0.3, y: 704 - h.h + (h.two ? 82 : 28), c: LANTERN_COLORS[i % 6] },
    { x: h.x + h.w * 0.72, y: 704 - h.h + (h.two ? 82 : 28), c: LANTERN_COLORS[(i + 3) % 6] },
  ]);
  return (
    <g data-prop="lanterns" style={vis('lanterns', scene)}>
      {spots.map((p, i) => (
        <g key={i}>
          <path d={`M${p.x} ${p.y - 30} L${p.x} ${p.y - 18}`} stroke={c('#3E2E24')} strokeWidth={1} />
          <Lantern x={p.x} y={p.y} color={p.c} s={0.62} i={i + 4} />
        </g>
      ))}
    </g>
  );
}

/** Đèn lồng lớn tiền cảnh, treo từ mép trên sân khấu. */
function HangingLanterns({ scene }: { scene: number }) {
  const c = useC();
  const hang = [
    { x: 170, len: 150, c: '#C8553D', s: 1.6 },
    { x: 330, len: 90, c: '#E0A43A', s: 1.25 },
    { x: 1270, len: 110, c: '#B83A72', s: 1.35 },
    { x: 1440, len: 170, c: '#D9763E', s: 1.7 },
  ];
  return (
    <g data-prop="hangLanterns" style={vis('hangLanterns', scene)}>
      {hang.map((l, i) => (
        <g key={i} data-float="">
          <path d={`M${l.x} -10 L${l.x} ${l.len - 20 * l.s}`} stroke={c('#2C2923')} strokeWidth={1.4} />
          <Lantern x={l.x} y={l.len} color={l.c} s={l.s} i={i} />
        </g>
      ))}
    </g>
  );
}

function FloatLights({ scene }: { scene: number }) {
  const lights = [
    { x: 420, y: 760 }, { x: 610, y: 800 }, { x: 760, y: 752 }, { x: 930, y: 830 }, { x: 1120, y: 780 }, { x: 1300, y: 846 },
  ];
  return (
    <g data-prop="floatLights" style={vis('floatLights', scene)}>
      <g data-move="">
        {lights.map((l, i) => (
          <g key={i} data-float=""><g transform={`translate(${l.x} ${l.y})`}>
            <circle r={34} fill="url(#jn-lantern-glow)" opacity={0.8} />
            <path d="M-14 0 L-9 -9 L-4 -3 L0 -12 L4 -3 L9 -9 L14 0Z" fill="#E7A0A8" />
            <path d="M-16 0 L16 0 L12 5 L-12 5Z" fill="#C0616F" />
            <circle cy={-8} r={2.4} fill="#FFE3A0" />
          </g></g>
        ))}
      </g>
    </g>
  );
}

function LanternReflections({ scene }: { scene: number }) {
  const xs = [170, 330, 520, 700, 860, 1060, 1270, 1440];
  return (
    <g data-prop="lanternRefl" style={vis('lanternRefl', scene)}>
      {xs.map((x, i) => (
        <g key={i} fill={LANTERN_COLORS[i % 6]} opacity={0.35}>
          <ellipse cx={x} cy={730 + (i % 3) * 22} rx={10} ry={4} />
          <ellipse cx={x + 4} cy={752 + (i % 3) * 22} rx={16} ry={3} />
          <ellipse cx={x - 3} cy={774 + (i % 3) * 22} rx={8} ry={2.5} />
        </g>
      ))}
    </g>
  );
}

/* ─────────── Cảnh 06: biển miền Trung ─────────── */

function Glints({ scene }: { scene: number }) {
  return (
    <g data-prop="glints" style={vis('glints', scene)} fill="#FFF3CF">
      {Array.from({ length: 16 }, (_, i) => (
        <rect key={i} x={860 - 70 + ((i * 53) % 140)} y={586 + i * 16} width={30 + ((i * 17) % 40)} height={3} rx={1.5} opacity={0.9 - i * 0.045} />
      ))}
    </g>
  );
}

/** Vệt trăng trên mặt nước (chỉ ban đêm): Ninh Bình, Hạ Long, Huế. Toạ độ khớp trăng trong NIGHT_SCENES. */
const MOON_PATHS: { name: string; x: number; top: number; bottom: number; n: number; spread: number }[] = [
  { name: 'moonTrangan', x: 1260, top: 654, bottom: 756, n: 8, spread: 90 },
  { name: 'moonHalong', x: 860, top: 576, bottom: 880, n: 15, spread: 150 },
  { name: 'moonHue', x: 1300, top: 670, bottom: 744, n: 6, spread: 110 },
];

function MoonGlints({ scene }: { scene: number }) {
  if (!useContext(NightContext)) return null;
  return (
    <>
      {MOON_PATHS.map(({ name, x, top, bottom, n, spread }) => (
        <g key={name} data-prop={name} style={vis(name, scene)} fill="#F3EEDD" aria-hidden="true">
          {Array.from({ length: n }, (_, i) => {
            const k = i / Math.max(1, n - 1);
            const w = 16 + ((i * 17) % 26) + k * 30;
            return (
              <rect key={i} x={x - w / 2 + (((i * 53) % 40) - 20) * (0.4 + k)} y={top + k * (bottom - top)} width={w} height={2.2 + k}
                rx={1.2} opacity={0.75 - k * 0.35} className="night-star" style={{ animationDelay: `${(i % 5) * 0.7}s` }} />
            );
          })}
          <ellipse cx={x} cy={(top + bottom) / 2} rx={spread} ry={(bottom - top) / 2 + 10} fill="url(#jn-lantern-glow)" opacity={0.12} />
        </g>
      ))}
    </>
  );
}

function Palms({ scene }: { scene: number }) {
  return (
    <g data-prop="palms" style={vis('palms', scene)}>
      <CoconutPalm x={70} y={712} h={250} lean={40} />
      <CoconutPalm x={210} y={728} h={200} lean={-28} s={0.9} />
      <CoconutPalm x={330} y={760} h={170} lean={34} s={0.8} />
    </g>
  );
}

function BasketBoats({ scene }: { scene: number }) {
  const c = useC();
  const boats = [
    { x: 700, y: 690, s: 1 },
    { x: 1010, y: 740, s: 1.2 },
    { x: 1230, y: 650, s: 0.8 },
  ];
  return (
    <g data-prop="basket" style={vis('basket', scene)}>
      {boats.map((b, i) => (
        <g key={i} data-float=""><g transform={`translate(${b.x} ${b.y}) scale(${b.s})`}>
          <ellipse cy={10} rx={34} ry={6} fill={c('#00000014')} />
          <path d="M-30 0 Q-28 16 0 17 Q28 16 30 0Z" fill={c('#5E4A36')} />
          <ellipse rx={30} ry={6} fill={c('#7F6548')} />
          <path d="M-26 1 Q0 6 26 1" stroke={c('#A88A5F')} strokeWidth={1.5} fill="none" />
          <Person x={4} y={2} scale={0.8} />
          <BoatLight x={24} y={-14} reflY={18} />
        </g></g>
      ))}
    </g>
  );
}

function FishingBoat({ scene }: { scene: number }) {
  const c = useC();
  // Ghe biển miền Trung sơn xanh, viền đỏ đất, có "mắt thuyền" ở mũi.
  return (
    <g data-prop="fishing" style={vis('fishing', scene)}>
      <g data-move=""><g transform="translate(520 612)">
        <path d="M-80 -10 L-70 10 L64 10 Q84 6 92 -16 L60 -8 L-60 -8Z" fill={c('#4E7C8C')} />
        <path d="M-76 -4 L80 -4" stroke={c('#B86F50')} strokeWidth={4} />
        <circle cx={74} cy={-2} r={5} fill={c('#FFF7E3')} />
        <circle cx={75} cy={-2} r={2.5} fill={c('#2C2923')} />
        <path d="M-10 -8 L-10 -84" stroke={c('#5A4636')} strokeWidth={3} />
        <path d="M-8 -80 L36 -24 L-8 -24Z" fill={c('#E7DCC4')} />
        <BoatLight x={-14} y={-46} reflY={12} />
        <BoatLight x={-74} y={-18} reflY={12} />
      </g></g>
    </g>
  );
}

/* ─────────── Cảnh 07: Mê Kông ─────────── */

function Coconuts({ scene }: { scene: number }) {
  return (
    <g data-prop="coconuts" style={vis('coconuts', scene)}>
      <CoconutPalm x={1120} y={600} h={200} lean={24} s={0.8} color="#61764F" />
      <CoconutPalm x={1260} y={592} h={240} lean={-20} s={0.85} color="#61764F" />
      <CoconutPalm x={1400} y={600} h={180} lean={30} s={0.75} color="#61764F" />
      <CoconutPalm x={180} y={600} h={170} lean={-26} s={0.7} color="#61764F" />
    </g>
  );
}

function Nipa({ scene }: { scene: number }) {
  const c = useC();
  // Dừa nước: bụi lá dài mọc sát mép nước.
  const clumps = [40, 170, 300, 420];
  return (
    <g data-prop="nipa" style={vis('nipa', scene)}>
      <g data-sway="">
        {clumps.map((x, i) => (
          <g key={i} stroke={c('#56704A')} strokeWidth={8} strokeLinecap="round" fill="none">
            <path d={`M${x} ${760 + i * 14} q-50 -90 -110 -110`} />
            <path d={`M${x} ${760 + i * 14} q-20 -110 -40 -150`} />
            <path d={`M${x} ${760 + i * 14} q20 -120 60 -150`} />
            <path d={`M${x} ${760 + i * 14} q50 -80 120 -96`} />
          </g>
        ))}
      </g>
    </g>
  );
}

function MarketBoats({ scene }: { scene: number }) {
  const c = useC();
  // Ghe chợ nổi: mui cong, "cây bẹo" treo hàng để khách nhìn từ xa.
  const boat = (x: number, y: number, s: number, fruit: string[]) => (
    <g data-float=""><g transform={`translate(${x} ${y}) scale(${s})`}>
      <ellipse cy={14} rx={110} ry={6} fill={c('#00000014')} />
      <path d="M-100 -8 Q-90 10 -50 12 L60 12 Q94 10 104 -10 Q60 -2 0 -2 Q-60 -2 -100 -8Z" fill={c('#6A4E3A')} />
      <path d="M-40 -2 Q-10 -46 30 -2Z" fill={c('#8C6E50')} />
      <path d="M-70 -4 L-70 -120" stroke={c('#5A4636')} strokeWidth={3} />
      {fruit.map((fc, k) => (
        <circle key={k} cx={-70 + (k % 2 ? 6 : -6)} cy={-110 + k * 10} r={7} fill={c(fc)} />
      ))}
      <Person x={72} y={-2} />
      <NightGlow x={-28} y={-14} width={42} height={10} rx={5} opacity={0.55} />
      <BoatLight x={100} y={-30} reflY={14} />
    </g></g>
  );
  return (
    <g data-prop="market" style={vis('market', scene)}>
      <g data-move="">
        {boat(640, 720, 1, ['#D9A441', '#7FA05A', '#C8553D'])}
        {boat(1000, 790, 1.2, ['#7FA05A', '#E0A43A', '#7FA05A', '#D9763E'])}
        {boat(1330, 700, 0.8, ['#E0A43A', '#C8553D'])}
      </g>
    </g>
  );
}

/* ─────────── Cảnh 08: toàn cảnh ─────────── */

function Panorama({ scene }: { scene: number }) {
  const c = useC();
  return (
    <g data-prop="pano" style={vis('pano', scene)}>
      {/* bậc ruộng nhỏ bên trái (miền Bắc) */}
      <g stroke={c('#B08A36')} strokeWidth={1.4} fill="none" opacity={0.7}>
        {[0, 1, 2, 3].map((k) => (
          <path key={k} d={`M-20 ${672 + k * 24} Q160 ${660 + k * 28} 360 ${716 + k * 30}`} />
        ))}
      </g>
      {/* thuyền nan giữa sông */}
      <g transform="translate(980 690) scale(0.7)">
        <path d="M-98 -6 Q-84 10 -40 12 L52 12 Q88 10 100 -8 Q60 0 0 0 Q-60 0 -98 -6Z" fill={c('#5A4636')} />
        <Person x={66} y={2} />
        <BoatLight x={-90} y={-26} reflY={14} />
      </g>
      {/* đèn lồng nhỏ và dừa ở bờ phía Nam (bên phải) */}
      <CoconutPalm x={1480} y={742} h={160} lean={-24} s={0.7} />
      <CoconutPalm x={1560} y={736} h={200} lean={20} s={0.75} />
      <g transform="translate(1380 700)">
        <Lantern x={0} y={0} color="#C8553D" s={0.7} i={40} />
        <Lantern x={34} y={-8} color="#E0A43A" s={0.6} i={41} />
      </g>
    </g>
  );
}

/* ─────────── Chim, sương, sóng (dùng xuyên suốt) ─────────── */

export function Birds() {
  const c = useC();
  const birds = [
    [0, 0, 1], [40, 14, 0.8], [76, -6, 0.9], [118, 20, 0.7], [150, 4, 0.75], [-40, 22, 0.7],
  ];
  return (
    <g data-l="birds"><g transform="translate(420 290)">
      <g data-move="">
        {birds.map(([x, y, s], i) => (
          <path key={i} d={`M${x - 10 * s} ${y} q${5 * s} ${-6 * s} ${10 * s} 0 q${5 * s} ${-6 * s} ${10 * s} 0`} stroke={c('#5B5146')} strokeWidth={1.6} fill="none" strokeLinecap="round" />
        ))}
      </g>
    </g></g>
  );
}

export function Mist({ scene, front = false }: { scene: number; front?: boolean }) {
  const o = scenesFor(useContext(NightContext))[scene].mist;
  return (
    <g data-l={front ? 'mistFront' : 'mist'} style={{ opacity: front ? o * 0.6 : o }}>
      {front ? (
        <>
          <ellipse cx={300} cy={600} rx={520} ry={70} fill="url(#jn-mist)" data-drift="" />
          <ellipse cx={1350} cy={640} rx={560} ry={80} fill="url(#jn-mist)" data-drift="" />
        </>
      ) : (
        <>
          <ellipse cx={520} cy={420} rx={640} ry={70} fill="url(#jn-mist)" data-drift="" />
          <ellipse cx={1250} cy={460} rx={560} ry={60} fill="url(#jn-mist)" data-drift="" />
          <ellipse cx={900} cy={520} rx={700} ry={54} fill="url(#jn-mist)" data-drift="" />
        </>
      )}
    </g>
  );
}

/** Tất cả vật thể theo đúng thứ tự lớp, chia theo vị trí so với mặt nước và đất gần. */
export function PropsBehindWater({ scene }: { scene: number }) {
  return (
    <>
      <Pavilion scene={scene} />
      <Coconuts scene={scene} />
      <ThienMu scene={scene} />
      <HoiAn scene={scene} />
      <EaveLanterns scene={scene} />
    </>
  );
}

export function PropsOnWater({ scene }: { scene: number }) {
  return (
    <>
      <LanternReflections scene={scene} />
      <Glints scene={scene} />
      <MoonGlints scene={scene} />
      <Sampan scene={scene} />
      <Junk scene={scene} />
      <HueBoat scene={scene} />
      <FloatLights scene={scene} />
      <FishingBoat scene={scene} />
      <BasketBoats scene={scene} />
      <MarketBoats scene={scene} />
    </>
  );
}

export function PropsFront({ scene }: { scene: number }) {
  return (
    <>
      <Terraces scene={scene} />
      <Palms scene={scene} />
      <Nipa scene={scene} />
      <Panorama scene={scene} />
      <RiceStalks scene={scene} />
      <HangingLanterns scene={scene} />
    </>
  );
}
