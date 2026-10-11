import { API_BASE_URL } from '@/lib/apiBase';

/**
 * Giọng Nàng Tấm. Câu trả lời được đọc MỘT lần, ngay trong lúc chữ đang hiện: chữ stream về tới đâu,
 * câu nào đã trọn thì gửi TTS câu đó (tải song song), phát lần lượt ⇒ giọng bắt đầu sau ~1 câu và theo kịp chữ.
 * Không có nút nghe lại (mỗi lần đọc là một lần gọi TTS trả phí).
 */
export type SpeechState = 'idle' | 'loading' | 'playing';

let audio: HTMLAudioElement | null = null;
let current: { id: string; state: SpeechState } | null = null;
const listeners = new Set<() => void>();

function setCurrent(next: typeof current) {
  current = next;
  listeners.forEach((l) => l());
}

export function subscribeSpeech(listener: () => void): () => void {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}

export function isSpeechPlaying(): boolean {
  return current?.state === 'playing';
}

// ── Đọc trực tiếp theo câu ───────────────────────────────────────────────────
/** Đoạn ngắn hơn mức này thì gom với câu sau (tránh gọi TTS cho "1." hay "Ừ."). */
const MIN_CHUNK = 40;
/** Ranh giới câu: dấu kết câu + khoảng trắng, hoặc xuống dòng. */
const BOUNDARY = /[.!?…:;](?=\s)|\n/g;

interface Live { id: string; offset: number; queue: Promise<string | null>[]; pumping: boolean; urls: string[] }
let live: Live | null = null;

/** Phần câu đã trọn trong `rest` (độ dài cắt), hoặc 0 nếu chưa đủ. */
export function sentenceCut(rest: string, done: boolean): number {
  if (done) return rest.length;
  let cut = 0;
  for (const m of rest.matchAll(BOUNDARY)) {
    const end = m.index! + m[0].length;
    if (end >= MIN_CHUNK) { cut = end; break; }
  }
  return cut;
}

async function fetchTts(text: string): Promise<string | null> {
  try {
    const res = await fetch(`${API_BASE_URL}/chat/tts`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'include',
      body: JSON.stringify({ text }),
    });
    if (!res.ok) return null;
    return URL.createObjectURL(await res.blob());
  } catch {
    return null;
  }
}

async function pump(l: Live) {
  if (l.pumping) return;
  l.pumping = true;
  while (live === l && l.queue.length > 0) {
    if (!current || current.id !== l.id) setCurrent({ id: l.id, state: 'loading' });
    const url = await l.queue.shift()!;
    if (live !== l) break;
    if (!url) continue; // câu lỗi TTS ⇒ bỏ qua, đọc tiếp câu sau
    l.urls.push(url);
    try {
      await playUntilEnd(l.id, url);
    } catch {
      // trình duyệt chặn autoplay ⇒ thôi đọc câu trả lời này (chữ vẫn hiện bình thường)
      break;
    }
  }
  l.pumping = false;
  if (live === l && l.queue.length === 0 && current?.id === l.id) {
    audio = null;
    setCurrent(null);
  }
}

/**
 * Gọi mỗi khi nội dung câu trả lời `id` thay đổi; `done` = đã stream xong.
 * Gọi với id mới ⇒ dừng câu trả lời cũ.
 */
export function feedSpeech(id: string, text: string, done: boolean): void {
  if (!live || live.id !== id) {
    stopSpeech();
    live = { id, offset: 0, queue: [], pumping: false, urls: [] };
  }
  const l = live;
  // Bản sửa của server có thể làm ngắn chữ ⇒ không lùi offset, chỉ đọc phần mới.
  if (text.length <= l.offset) return;
  const rest = text.slice(l.offset);
  const cut = sentenceCut(rest, done);
  if (cut === 0) return;
  const chunk = rest.slice(0, cut).trim();
  l.offset += cut;
  if (chunk) {
    l.queue.push(fetchTts(chunk));
    void pump(l);
  }
}

export function stopSpeech(): void {
  audio?.pause();
  audio = null;
  if (live) {
    live.urls.forEach((u) => URL.revokeObjectURL(u));
    live = null;
  }
  if (current) setCurrent(null);
}

function playUntilEnd(id: string, url: string): Promise<void> {
  return new Promise((resolve, reject) => {
    const a = new Audio(url);
    audio = a;
    a.onended = () => resolve();
    a.onerror = () => resolve();
    a.onpause = () => resolve(); // stopSpeech() ⇒ pause ⇒ vòng phát thoát ra
    a.play().then(() => { if (audio === a) setCurrent({ id, state: 'playing' }); }, reject);
  });
}

/**
 * Phát file audio có sẵn (lời chào). Trả false nếu trình duyệt chặn autoplay vì user chưa
 * tương tác với trang — caller thử lại sau cú click/phím đầu tiên.
 */
export async function playSpeechUrl(id: string, url: string): Promise<boolean> {
  stopSpeech();
  setCurrent({ id, state: 'loading' });
  try {
    const a = new Audio(url);
    audio = a;
    a.onended = () => { if (audio === a) stopSpeech(); };
    await a.play();
    if (audio === a) setCurrent({ id, state: 'playing' });
    return true;
  } catch {
    if (current?.id === id) setCurrent(null);
    return false;
  }
}
