'use client';

import { useCallback, useEffect, useRef, useState, useSyncExternalStore, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import { Pause, Play, Volume2, VolumeX, X } from 'lucide-react';
import type { Lang } from '@/lib/routes';
import { tr } from '@/lib/i18n';
import { isSpeechPlaying, playSpeechUrl, stopSpeech, subscribeSpeech } from '@/lib/tts';
import { JOURNEY_SPEECH } from '@/content/journeySpeech';
import { speechKey, TAM_MUTE_KEY, type Element } from '@/lib/journey';

/** Tạm dùng ảnh Nàng Tấm trong hộp — thay bằng avatar Nàng Tấm Quan họ khi có ảnh. */
const TAM_AVATAR = '/images/dolls/nang-tam/nang-tam-trong-hop.webp';
const CSS = `@keyframes tam-wave{0%,100%{transform:scaleY(.25)}50%{transform:scaleY(1)}}
@keyframes tam-ring{0%{box-shadow:0 0 0 0 rgba(240,140,183,.7)}100%{box-shadow:0 0 0 14px rgba(240,140,183,0)}}`;

interface Line { key: 'intro' | Element; text: string; label: string }

/**
 * Hộp thoại "Tấm kể": máy tính nổi góc phải dưới, điện thoại là tấm trượt ở đáy.
 * Phát MP3 làm sẵn (JOURNEY_SPEECH, giọng MiniMax) qua playSpeechUrl. Chưa có MP3 ⇒ chỉ hiện chữ.
 * Tắt tiếng dùng cờ riêng TAM_MUTE_KEY — không đụng tới giọng chatbot.
 */
export function TamDialog({ tour, stop, lang, line }: { tour: string; stop: string; lang: Lang; line: Line }) {
  const t = tr(lang).tours;
  const [open, setOpen] = useState(true);
  const [muted, setMuted] = useState(false);
  const [needTap, setNeedTap] = useState(false);
  const id = speechKey(tour, stop, line.key, lang);
  const speaking = useSyncExternalStore(subscribeSpeech, () => isSpeechPlaying(id), () => false);
  const mutedRef = useRef(false);
  const seq = useRef(0);
  // Gắn vào body: tổ tiên `.screen-enter` có transform ⇒ position:fixed bên trong bị neo theo trang, không theo màn hình.
  const [host, setHost] = useState<HTMLElement | null>(null);

  const hush = stopSpeech;

  const play = useCallback((l: Line) => {
    hush();
    const key = speechKey(tour, stop, l.key, lang);
    const url = JOURNEY_SPEECH[key]?.url;
    if (mutedRef.current || !url) return; // chưa có MP3 ⇒ chỉ hiện chữ
    // Trình duyệt chặn tự phát ⇒ nút Nghe nhấp nháy "Bấm để nghe", không báo lỗi.
    // seq: lần phát cũ bị ngắt (đổi giác quan) cũng trả false ⇒ chỉ tin kết quả của lần mới nhất.
    const n = ++seq.current;
    void playSpeechUrl(key, url, true).then((ok) => { if (seq.current === n) setNeedTap(!ok); });
  }, [hush, lang, stop, tour]);

  useEffect(() => {
    try { mutedRef.current = localStorage.getItem(TAM_MUTE_KEY) === '1'; } catch { /* chế độ riêng tư */ }
    // eslint-disable-next-line react-hooks/set-state-in-effect -- localStorage chỉ có ở trình duyệt
    setMuted(mutedRef.current);
    setHost(document.body);
  }, []);

  // Vào trang / đổi giác quan ⇒ đọc câu tương ứng; rời trang ⇒ dừng.
  useEffect(() => {
    const id = setTimeout(() => play(line), 500);
    return () => clearTimeout(id);
  }, [line, play]);
  useEffect(() => hush, [hush]);

  const toggleMute = () => {
    const m = !muted;
    mutedRef.current = m;
    setMuted(m);
    try { localStorage.setItem(TAM_MUTE_KEY, m ? '1' : '0'); } catch { /* chế độ riêng tư */ }
    if (m) hush();
  };
  const replay = () => {
    if (speaking) { hush(); return; }
    if (muted) { mutedRef.current = false; setMuted(false); try { localStorage.setItem(TAM_MUTE_KEY, '0'); } catch { /* */ } }
    play(line);
  };

  const iconBtn = 'flex h-11 w-11 shrink-0 items-center justify-center rounded-full';
  const portal = (ui: ReactNode) => (host ? createPortal(ui, host) : null);
  if (!open) {
    return portal(
      <button type="button" onClick={() => setOpen(true)} aria-label={t.tamOpen}
        className="fixed bottom-4 right-4 z-50 h-16 w-16 overflow-hidden rounded-full border-2 border-hong-sen bg-white lg:bottom-6 lg:right-6"
        style={{ animation: 'tam-ring 1.8s ease-out infinite' }}>
        <style>{CSS}</style>
        {/* eslint-disable-next-line @next/next/no-img-element -- ảnh tĩnh nhỏ */}
        <img src={TAM_AVATAR} alt="" className="h-full w-full object-cover" />
      </button>,
    );
  }

  return portal(
    <aside aria-label={t.tamTells}
      className="fixed inset-x-0 bottom-0 z-50 flex flex-col gap-2 rounded-t-3xl border-t border-hong-sen/40 bg-[#1E1D29]/95 px-4 pb-4 pt-3 text-[#EFE9E1] shadow-[0_-16px_40px_rgba(0,0,0,.45)] backdrop-blur-md lg:inset-x-auto lg:bottom-6 lg:right-6 lg:w-[380px] lg:gap-3 lg:rounded-3xl lg:border lg:p-5">
      <style>{CSS}</style>
      <div className="flex items-center gap-2.5">
        {/* eslint-disable-next-line @next/next/no-img-element -- ảnh tĩnh nhỏ */}
        <img src={TAM_AVATAR} alt="" className="h-10 w-10 shrink-0 rounded-full bg-white object-cover lg:h-12 lg:w-12"
          style={{ animation: speaking ? 'tam-ring 1.4s ease-out infinite' : 'none' }} />
        <div className="min-w-0 flex-1">
          <p className="font-hand text-xl leading-none text-[#F08CB7] lg:text-2xl">{t.tamTells}</p>
          <p className="mt-0.5 truncate text-[11px] font-bold text-[#C2BAC6] lg:text-xs">
            {muted ? t.tamMutedStatus : needTap ? t.tamTapToListen : line.label}
          </p>
        </div>
        <span aria-hidden className="flex h-5 items-center gap-[3px]">
          {[0, 1, 2, 3, 4].map((i) => (
            <span key={i} className="h-5 w-[3px] rounded-full bg-[#F08CB7]"
              style={{ transform: 'scaleY(.25)', animation: speaking ? `tam-wave ${0.6 + (i % 3) * 0.15}s ease-in-out ${i * 0.08}s infinite` : 'none' }} />
          ))}
        </span>
        <button type="button" onClick={replay} aria-label={speaking ? t.stopListening : t.listen}
          className={`${iconBtn} bg-hong-sen text-white`} style={{ animation: needTap && !speaking ? 'tam-ring 1.4s ease-out infinite' : 'none' }}>
          {speaking ? <Pause aria-hidden className="h-4 w-4" /> : <Play aria-hidden className="h-4 w-4" />}
        </button>
        <button type="button" onClick={toggleMute} aria-pressed={muted} aria-label={muted ? t.tamUnmute : t.tamMute}
          className={`${iconBtn} border border-white/25 hover:bg-white/10`}>
          {muted ? <VolumeX aria-hidden className="h-5 w-5" /> : <Volume2 aria-hidden className="h-5 w-5" />}
        </button>
        <button type="button" onClick={() => { hush(); setOpen(false); }} aria-label={t.tamClose}
          className={`${iconBtn} border border-white/25 hover:bg-white/10`}>
          <X aria-hidden className="h-4 w-4" />
        </button>
      </div>
      <p aria-live="polite" className="line-clamp-3 text-sm leading-relaxed lg:line-clamp-none lg:text-base">{line.text}</p>
      <p className="hidden text-xs leading-snug text-[#9A96A8] lg:block">{t.tamMuteNote}</p>
    </aside>,
  );
}
