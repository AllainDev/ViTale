import { API_BASE_URL } from '@/lib/apiBase';

/**
 * Nút loa đọc câu trả lời. Một Audio dùng chung cho cả khung chat: bấm loa câu khác thì
 * câu đang đọc dừng. MP3 cache theo id tin nhắn ⇒ nghe lại không tốn thêm lượt gọi TTS (trả phí).
 * ponytail: object URL không revoke — ~100 KB/câu, chỉ sống trong tab; thêm LRU nếu phiên rất dài.
 */
export type SpeechState = 'idle' | 'loading' | 'playing' | 'error';

let audio: HTMLAudioElement | null = null;
let current: { id: string; state: SpeechState } | null = null;
const cache = new Map<string, string>();
const listeners = new Set<() => void>();

function setCurrent(next: typeof current) {
  current = next;
  listeners.forEach((l) => l());
}

export function subscribeSpeech(listener: () => void): () => void {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}

export function speechStateOf(id: string): SpeechState {
  return current?.id === id ? current.state : 'idle';
}

export function isSpeechPlaying(): boolean {
  return current?.state === 'playing';
}

export function stopSpeech(): void {
  audio?.pause();
  audio = null;
  if (current) setCurrent(null);
}

/** Bấm lần 1: tải + phát; bấm lại khi đang tải/đang phát: dừng; lỗi thì bấm lại để thử lại. */
export async function toggleSpeech(id: string, text: string): Promise<void> {
  if (current?.id === id && current.state !== 'error') {
    stopSpeech();
    return;
  }
  stopSpeech();
  setCurrent({ id, state: 'loading' });
  try {
    let url = cache.get(id);
    if (!url) {
      const res = await fetch(`${API_BASE_URL}/chat/tts`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ text }),
      });
      if (!res.ok) throw new Error(`TTS HTTP ${res.status}`);
      url = URL.createObjectURL(await res.blob());
      cache.set(id, url);
    }
    if (current?.id !== id) return; // user đã dừng hoặc bấm loa khác trong lúc chờ
    await startAudio(id, url);
  } catch (err) {
    console.warn('[tts] failed', err);
    if (current?.id === id) setCurrent({ id, state: 'error' });
  }
}

/**
 * Phát file audio có sẵn (lời chào). Trả false nếu trình duyệt chặn autoplay vì user chưa
 * tương tác với trang — caller thử lại sau cú click/phím đầu tiên.
 */
export async function playSpeechUrl(id: string, url: string): Promise<boolean> {
  stopSpeech();
  setCurrent({ id, state: 'loading' });
  try {
    await startAudio(id, url);
    return true;
  } catch {
    if (current?.id === id) setCurrent(null);
    return false;
  }
}

async function startAudio(id: string, url: string): Promise<void> {
  const a = new Audio(url);
  audio = a;
  a.onended = () => { if (audio === a) stopSpeech(); };
  await a.play();
  if (audio === a) setCurrent({ id, state: 'playing' });
}
