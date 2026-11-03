import { API_BASE_URL } from '@/lib/apiBase';
import { STATIC_SPEECH } from '@/content/staticSpeech';
import { sentenceCut, speakablePart } from './speechChunks';

export { sentenceCut };

/**
 * Giọng Nàng Tấm. Câu trả lời được đọc MỘT lần: chữ stream về tới đâu, câu nào đã trọn thì gửi TTS câu đó
 * (tải song song), phát lần lượt. Chữ trên màn hình ghìm theo giọng (revealLimit) ⇒ chữ và giọng đi cùng nhau.
 * Không có nút nghe lại (mỗi lần đọc là một lần gọi TTS trả phí).
 */
export type SpeechState = 'idle' | 'loading' | 'playing';

let audio: HTMLAudioElement | null = null;
let current: { id: string; state: SpeechState } | null = null;

/**
 * FINDINGS V4-005: Safari (iPhone/Mac) chỉ cho phát tiếng trên phần tử audio ĐÃ TỪNG play() trong một cú chạm.
 * Giọng đọc phát sau khi stream/TTS về (ngoài cú chạm) ⇒ mỗi câu một `new Audio()` bị chặn hết.
 * ⇒ Dùng chung 1 phần tử, "mở khoá" bằng 1 đoạn im lặng ở cú chạm / phím đầu tiên trên trang.
 */
const SILENT = 'data:audio/wav;base64,UklGRnQAAABXQVZFZm10IBAAAAABAAEAQB8AAEAfAAABAAgAZGF0YVAAAACAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgA==';
let shared: HTMLAudioElement | null = null;
function player(): HTMLAudioElement {
  return (shared ??= new Audio());
}

let unlocked = false;
export function unlockAudio(): void {
  if (unlocked) return;
  unlocked = true;
  const a = player();
  if (!a.paused) return; // đang phát thật ⇒ trình duyệt đã cho phép
  a.src = SILENT;
  // Promise.resolve: play() của jsdom (test) trả undefined. Bị chặn ⇒ thử lại ở cú chạm sau.
  Promise.resolve(a.play()).then(() => { if (a.getAttribute('src') === SILENT) a.pause(); }, () => { unlocked = false; });
}

if (typeof window !== 'undefined') {
  window.addEventListener('pointerdown', unlockAudio, true);
  window.addEventListener('keydown', unlockAudio, true);
}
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

/** Đang tải hoặc đang đọc một câu trả lời (Safari chặn tiếng ⇒ coi như xong). */
export function isSpeechBusy(): boolean {
  return current !== null && !live?.blocked;
}

// ── Đọc trực tiếp theo câu (cắt câu: lib/speechChunks.ts) ───────────────────

interface Chunk { start: number; end: number; url: Promise<string | null> }
interface Live {
  id: string;
  offset: number;
  queue: Chunk[];
  pumping: boolean;
  urls: string[];
  /** Chữ được hiện tới đâu: hết câu đã đọc xong (câu đang đọc thì hiện dần theo thời gian phát). */
  revealed: number;
  playing: { start: number; end: number; audio: HTMLAudioElement } | null;
  done: boolean;
  /** Trình duyệt chặn autoplay ⇒ không ghìm chữ nữa. */
  blocked: boolean;
}
let live: Live | null = null;

/**
 * V4-07: hết trần ký tự giọng đọc (429 TTS_BUDGET_EXHAUSTED) ⇒ tới `until` không gọi API nữa, chỉ phát MP3 tĩnh.
 * `hitId` = câu trả lời hiện dòng báo. Mất khi tải lại trang (lần sau gọi API nhận 429 và báo lại 1 lần — chấp nhận).
 */
let voiceBudget: { hitId: string; until: number } | null = null;

export function isVoiceBudgetExhausted(id: string): boolean {
  return voiceBudget?.hitId === id;
}

async function fetchTts(id: string, text: string, language: string): Promise<string | null> {
  // Câu demo / chấm vàng: MP3 làm sẵn (khách cũng nghe được, không gọi API). "" = đoạn không có gì để đọc.
  if (Object.prototype.hasOwnProperty.call(STATIC_SPEECH, text)) return STATIC_SPEECH[text] || null;
  if (voiceBudget && Date.now() < voiceBudget.until) return null;
  try {
    const res = await fetch(`${API_BASE_URL}/chat/tts`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'include',
      body: JSON.stringify({ text, language }),
    });
    if (res.status === 429) {
      const body = await res.json().catch(() => null) as { errorCode?: string; details?: { resetAt?: string } } | null;
      if (body?.errorCode === 'TTS_BUDGET_EXHAUSTED' && !(voiceBudget && Date.now() < voiceBudget.until)) {
        voiceBudget = { hitId: id, until: Date.parse(body.details?.resetAt ?? '') || Date.now() + 3_600_000 };
        notify();
      }
      return null;
    }
    // 204: câu chỉ có nguồn/link ⇒ không đọc; 401 TTS_LOGIN_REQUIRED (khách) ⇒ im như lỗi khác
    if (!res.ok || res.status === 204) return null;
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
    const chunk = l.queue.shift()!;
    const url = await chunk.url;
    if (live !== l) break;
    if (!url) { l.revealed = chunk.end; notify(); continue; } // câu lỗi TTS ⇒ hiện chữ, đọc tiếp câu sau
    l.urls.push(url);
    try {
      await playUntilEnd(l, chunk, url);
    } catch {
      // trình duyệt chặn autoplay ⇒ thôi đọc câu trả lời này, chữ hiện bình thường
      l.blocked = true;
      notify();
      break;
    }
    l.revealed = chunk.end;
    l.playing = null;
  }
  l.pumping = false;
  if (live === l && l.queue.length === 0 && current?.id === l.id) {
    audio = null;
    setCurrent(null);
  }
}

function notify() { listeners.forEach((fn) => fn()); }

/**
 * Chữ của câu trả lời `id` được hiện tới ký tự nào để đi cùng giọng đọc; null = không ghìm (hiện hết).
 * Câu đang đọc: hiện dần theo tỉ lệ thời gian đã phát.
 */
export function revealLimit(id: string): number | null {
  const l = live;
  if (!l || l.id !== id || l.blocked) return null;
  if (l.done && !l.playing && l.queue.length === 0 && !l.pumping) return null;
  const p = l.playing;
  if (!p) return l.revealed;
  const d = p.audio.duration;
  const frac = Number.isFinite(d) && d > 0 ? Math.min(1, p.audio.currentTime / d) : 0;
  return Math.round(p.start + (p.end - p.start) * frac);
}

/**
 * Gọi mỗi khi nội dung câu trả lời `id` thay đổi; `done` = đã stream xong.
 * Gọi với id mới ⇒ dừng câu trả lời cũ.
 */
/** `language` = ngôn ngữ CÂU TRẢ LỜI (server gửi qua SSE meta, có thể khác ngôn ngữ trang) ⇒ đọc đúng giọng. */
export function feedSpeech(id: string, text: string, done: boolean, language = 'vi'): void {
  // Không ở màn chat, hoặc câu trả lời này đã bị dừng đọc (rời màn rồi quay lại) ⇒ không đọc (lại từ đầu).
  if (!enabled || muted || id === silenced) return;
  text = speakablePart(text);
  if (!live || live.id !== id) {
    stopSpeech();
    live = { id, offset: 0, queue: [], pumping: false, urls: [], revealed: 0, playing: null, done: false, blocked: false };
  }
  const l = live;
  // Bản sửa của server có thể làm ngắn chữ ⇒ không lùi offset, chỉ đọc phần mới.
  while (text.length > l.offset) {
    const rest = text.slice(l.offset);
    const cut = sentenceCut(rest, done);
    if (cut === 0) break;
    const start = l.offset;
    l.offset += cut;
    const chunk = rest.slice(0, cut).trim();
    if (chunk) l.queue.push({ start, end: l.offset, url: fetchTts(id, chunk, language) });
    else l.revealed = Math.max(l.revealed, l.offset);
  }
  if (done) l.done = true;
  if (l.queue.length > 0) void pump(l);
  else notify();
}

/**
 * Khách tắt giọng (nút loa ở thanh trên màn chat) ⇒ không đọc, không gọi TTS; chữ vẫn gõ dần như thường.
 * Tắt giữa chừng ⇒ dừng câu đang đọc, chữ chạy nốt. Nhớ qua localStorage (lỗi / chế độ riêng tư ⇒ mặc định bật).
 */
const MUTE_KEY = 'vitale.voiceMuted';
let muted = (() => {
  try { return typeof window !== 'undefined' && window.localStorage.getItem(MUTE_KEY) === '1'; } catch { return false; }
})();

export function isVoiceMuted(): boolean {
  return muted;
}

export function setVoiceMuted(on: boolean): void {
  muted = on;
  try { window.localStorage.setItem(MUTE_KEY, on ? '1' : '0'); } catch { /* private mode */ }
  if (on) stopSpeech();
  else notify();
}

/** Chỉ màn chat bật giọng đọc; rời màn ⇒ tắt + dừng câu đang đọc (chữ vẫn stream tiếp ở ChatContext). */
let enabled = false;
let silenced: string | null = null;
export function setSpeechEnabled(on: boolean): void {
  enabled = on;
  if (!on) stopSpeech();
}

export function stopSpeech(): void {
  audio?.pause();
  audio = null;
  if (live) {
    silenced = live.id;
    live.urls.forEach((u) => { if (u.startsWith('blob:')) URL.revokeObjectURL(u); });
    live = null;
  }
  if (current) setCurrent(null);
  else notify();
}

function playUntilEnd(l: Live, chunk: Chunk, url: string): Promise<void> {
  return new Promise((resolve, reject) => {
    const a = player();
    a.src = url;
    audio = a;
    l.playing = { start: chunk.start, end: chunk.end, audio: a };
    a.onended = () => resolve();
    a.onerror = () => resolve();
    a.onpause = () => resolve(); // stopSpeech() ⇒ pause ⇒ vòng phát thoát ra
    // Báo mỗi khung hình (không dùng timeupdate ~4 lần/giây ⇒ chữ nhảy từng cục) ⇒ chữ chạy đều theo giọng.
    const tick = () => { if (audio !== a || a.paused || a.ended) return; notify(); requestAnimationFrame(tick); };
    a.onplaying = () => requestAnimationFrame(tick);
    a.play().then(() => { if (audio === a) setCurrent({ id: l.id, state: 'playing' }); }, reject);
  });
}

/**
 * Phát file audio có sẵn (lời chào). Trả false nếu trình duyệt chặn autoplay vì user chưa
 * tương tác với trang — caller thử lại sau cú click/phím đầu tiên.
 */
export async function playSpeechUrl(id: string, url: string): Promise<boolean> {
  if (muted) return true; // đã tắt giọng ⇒ coi như phát xong, caller không thử lại
  stopSpeech();
  setCurrent({ id, state: 'loading' });
  try {
    const a = player();
    a.onpause = null; // handler của lần đọc câu trả lời trước
    a.onplaying = null;
    a.src = url;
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
