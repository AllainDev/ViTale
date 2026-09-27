'use client';

/**
 * AnimatedBackground — nền riêng cho màn trò chuyện với nhân vật Quan họ.
 *   • Sáng: ảnh đầm sen hồng; tối: ảnh đèn lồng Hội An — làm mờ nhẹ, trôi rất chậm.
 *   • Lớp phủ màu giấy dó / màu trà để nhân vật và chữ luôn dễ đọc.
 *   • Vài đốm màu vàng nón / hồng sen trôi rất chậm (CSS, không vòng lặp JS).
 *   • Cánh sen rơi lững lờ; tắt hết khi người dùng chọn giảm chuyển động.
 */

export function AnimatedBackground() {
  return (
    <div className="absolute inset-0 overflow-hidden pointer-events-none bg-giay-vang dark:bg-[#1C1714] transition-colors" data-testid="chat-background">
      {/* Ảnh nền: sáng = đầm sen hồng buổi sớm, tối = đèn lồng phố Hội ban đêm.
          Ảnh Unsplash (giấy phép Unsplash): Joydeep Sensarma / Steven Wilcox. */}
      <div
        className="absolute -inset-6 bg-cover bg-center mai-bg-drift dark:hidden"
        style={{ backgroundImage: "url('/images/chat/chat-bg-light.webp')", filter: 'blur(0.5px) saturate(1.05)' }}
      />
      <div
        className="absolute -inset-6 bg-cover bg-center mai-bg-drift hidden dark:block"
        style={{ backgroundImage: "url('/images/chat/chat-bg-dark.webp')", filter: 'blur(0.6px) saturate(1.1)' }}
      />

      {/* Lớp phủ giấy dó để nhân vật và chữ nổi lên */}
      <div className="absolute inset-0 bg-gradient-to-b from-kem/45 via-giay-vang/15 to-hong-nhat/70
                      dark:from-[#1C1714]/45 dark:via-[#1C1714]/10 dark:to-[#1C1714]/80" />
      <div
        className="absolute inset-0"
        style={{ background: 'radial-gradient(ellipse 60% 70% at 50% 45%, rgba(255,247,227,0.35) 0%, transparent 65%)' }}
      />
      <div
        className="absolute inset-0 hidden dark:block"
        style={{ background: 'radial-gradient(ellipse 55% 65% at 50% 45%, rgba(28,23,20,0.35) 0%, transparent 70%)' }}
      />

      <div className="dark:hidden">
        {LIGHT_BLOBS.map((blob, i) => <BlobDiv key={i} blob={blob} index={i} />)}
      </div>
      <div className="hidden dark:block">
        {DARK_BLOBS.map((blob, i) => <BlobDiv key={i} blob={blob} index={i} />)}
      </div>

      {/* Cánh sen rơi */}
      {PETALS.map((p, i) => (
        <svg
          key={i}
          viewBox="0 0 20 32"
          aria-hidden="true"
          className="absolute top-0 mai-petal"
          style={{
            left: p.left,
            width: p.size,
            height: p.size * 1.6,
            animationDuration: `${p.duration}s`,
            animationDelay: `${p.delay}s`,
            opacity: p.opacity,
          }}
        >
          <path d="M10 1 C 18 9, 18 23, 10 31 C 2 23, 2 9, 10 1 Z" fill="#F4C4D6" />
          <path d="M10 5 C 13 12, 13 22, 10 28" stroke="#B83A72" strokeOpacity="0.25" strokeWidth="1" fill="none" />
        </svg>
      ))}

      {/* Viền tối nhẹ để mắt dồn vào giữa */}
      <div
        className="absolute inset-0"
        style={{ background: 'radial-gradient(ellipse at 50% 40%, transparent 55%, rgba(113,91,66,0.10) 100%)' }}
      />
    </div>
  );
}

type Blob = { color: string; size: number; left: string; top: string; duration: number; delay: string; opacity: number };

const LIGHT_BLOBS: Blob[] = [
  { color: '#EFC75E', size: 520, left: '-10%', top: '8%',  duration: 20, delay: '0s',   opacity: 0.30 }, // vàng nón
  { color: '#F4C4D6', size: 500, left: '72%',  top: '4%',  duration: 24, delay: '-5s',  opacity: 0.45 }, // hồng phấn
  { color: '#8FAEAA', size: 560, left: '6%',   top: '70%', duration: 26, delay: '-9s',  opacity: 0.18 }, // xanh nước
  { color: '#FCE8EF', size: 460, left: '70%',  top: '64%', duration: 22, delay: '-13s', opacity: 0.60 }, // hồng nhạt
];

const DARK_BLOBS: Blob[] = [
  { color: '#6B5424', size: 520, left: '-10%', top: '8%',  duration: 20, delay: '0s',   opacity: 0.45 },
  { color: '#5C2A3A', size: 500, left: '72%',  top: '4%',  duration: 24, delay: '-5s',  opacity: 0.50 },
  { color: '#1F3F32', size: 560, left: '6%',   top: '70%', duration: 26, delay: '-9s',  opacity: 0.40 },
  { color: '#4A2436', size: 460, left: '70%',  top: '64%', duration: 22, delay: '-13s', opacity: 0.45 },
];

const PETALS = [
  { left: '8%',  size: 12, duration: 19, delay: -2,  opacity: 0.75 },
  { left: '22%', size: 9,  duration: 23, delay: -11, opacity: 0.6 },
  { left: '41%', size: 11, duration: 21, delay: -6,  opacity: 0.55 },
  { left: '63%', size: 13, duration: 25, delay: -16, opacity: 0.7 },
  { left: '79%', size: 9,  duration: 20, delay: -8,  opacity: 0.6 },
  { left: '92%', size: 11, duration: 27, delay: -20, opacity: 0.65 },
];

function BlobDiv({ blob, index }: { blob: Blob; index: number }) {
  return (
    <div
      className={`absolute rounded-full ${index % 2 === 0 ? 'mai-blob-a' : 'mai-blob-b'}`}
      style={{
        left: blob.left,
        top: blob.top,
        width: blob.size,
        height: blob.size,
        background: `radial-gradient(circle, ${blob.color} 0%, transparent 70%)`,
        filter: 'blur(60px)',
        opacity: blob.opacity,
        animationDuration: `${blob.duration}s`,
        animationDelay: blob.delay,
        willChange: 'transform',
      }}
    />
  );
}
