'use client';
import { useState, useRef, useCallback, useEffect } from 'react';
import dynamic from 'next/dynamic';
import { tr } from '../../lib/i18n';
import { useChat } from '@/context/ChatContext';
import { useActiveDoll } from '@/context/ActiveDollContext';
import { format } from '../../lib/i18n';

import type { AvatarGesture } from '../AvatarRenderer';
import {
  ACCESSORY_ZONES,
  ALL_ACCESSORY_KEYS,
  getAccessoryDisplay,
  type AccessoryKey,
} from '@/lib/accessoryStories';
import { AccessoryHotZones } from './AccessoryHotZones';
import { playSpeechUrl } from '@/lib/tts';

const AvatarRenderer = dynamic(
  () => import('../AvatarRenderer'),
  {
    ssr: false,
    loading: () => (
      <div className="w-full h-full flex items-center justify-center">
        <div className="w-6 h-6 rounded-full border-2 border-hong-phan border-t-hong-sen animate-spin" />
      </div>
    ),
  }
);

interface AvatarStageProps {
  animTag?: 'idle' | 'talking';
  onAvatarLoaded?: () => void;
  /** External ref to attach pointer-tracking listeners. Defaults to internal ref. */
  pointerRef?: React.RefObject<HTMLElement | null>;
  /** When true, renders a compact variant for mobile (smaller scene, simpler). */
  compact?: boolean;
  /** Optional override for the 3D model camera distance. */
  cameraDistance?: number;
  /** Layout mode:
   *   'inline'      — fills parent (default; used inside flex/grid items)
   *   'floating'    — fixed bottom-right; hidden on mobile (< md) — does NOT
   *                    shrink chat content; classic "companion beside chat" UX
   *   'fullscreen'  — absolute inset-0, centered, scale lớn (3.5). UI overlays
   *                    đè lên (glassmorphism). Dùng cho CompanionPanel.
   */
  position?: 'inline' | 'floating' | 'fullscreen';
  /** V-32.9: tap-on-accessory handler. Nhận key (hat / ao / dayDeoEo) khi user
   * chạm vào hot-zone trên 3D model. Nếu không pass, hot-zones bị ẩn. */
  onAccessoryTap?: (key: AccessoryKey) => void;
  /**
   * V-32.9b: forward từ CompanionPanel — tín hiệu "user đang idle, hiện hint dots".
   * Default false → dots ẩn.
   */
  accessoryHintsActive?: boolean;
}

/**
 * AvatarStage — Nàng Tấm 3D companion. Always interactive:
 *   • Pointer-tracking: head/eyes follow finger/cursor anywhere on the page
 *     (or scoped to a `pointerRef` parent container).
 *   • Lời chào:        model tải xong ⇒ vẫy tay + hiện câu chào + đọc bằng giọng MiniMax
 *     (MP3 tạo sẵn ở public/audio, theo ngôn ngữ đang chọn) — một lần mỗi lần vào màn hình.
 *   • Visual scale:    full (~260-340px wide) or compact (~80-160px mobile).
 *
 * Designed to live INSIDE the chat layout — never `fixed`, never in a modal
 * bubble. Coexists with chat content as a side rail (desktop) or compact
 * companion (mobile).
 */
export function AvatarStage({
  animTag = 'idle',
  onAvatarLoaded,
  pointerRef,
  compact = false,
  cameraDistance = 4.5,
  position = 'inline',
  onAccessoryTap,
  accessoryHintsActive = false,
}: AvatarStageProps) {
  const { language } = useChat();
  const tc = tr(language).chat;
  // V12: model của búp bê đang chọn (undefined ⇒ AvatarRenderer dùng model mặc định).
  const { active } = useActiveDoll();
  const modelUrl = active?.model?.url;
  const modelKey = modelUrl ?? 'default';
  const [loadedKey, setLoadedKey] = useState<string | null>(null);
  const loadingModel = loadedKey !== modelKey;
  const activeName = active ? (language === 'vi' ? (active.nameVi ?? active.nameEn) : active.nameEn) : '';
  // Tỉ lệ / độ cao admin chỉnh (mặc định 2.0 / -1.2) áp TƯƠNG ĐỐI lên khung từng layout,
  // để búp bê mặc định giữ đúng khung cũ.
  const scaleFactor = (active?.model?.scale ?? 2.0) / 2.0;
  const offsetY = (active?.model?.positionY ?? -1.2) - -1.2;
  const [look, setLook] = useState({ x: 0, y: 0 });
  const lookTimerRef = useRef<NodeJS.Timeout | null>(null);
  const stageRef = useRef<HTMLDivElement>(null);

  // ── Pointer-tracking — attach to parentRef if provided, else stageRef.
  useEffect(() => {
    const target = (pointerRef?.current ?? stageRef.current);
    if (!target) return;

    let raf = 0;
    let pending = { x: 0, y: 0 };

    const handleMove = (clientX: number, clientY: number) => {
      const rect = target.getBoundingClientRect();
      const x = ((clientX - rect.left) / rect.width) * 2 - 1;
      const y = ((clientY - rect.top) / rect.height) * 2 - 1;
      pending = {
        x: Math.max(-1, Math.min(1, x)),
        y: Math.max(-1, Math.min(1, y)),
      };
      if (!raf) {
        raf = requestAnimationFrame(() => {
          setLook(pending);
          raf = 0;
        });
      }
    };

    const onMouseMove = (e: MouseEvent) => handleMove(e.clientX, e.clientY);
    const onTouchMove = (e: TouchEvent) => {
      const t = e.touches[0]; if (t) handleMove(t.clientX, t.clientY);
    };
    const onLeave = () => {
      if (lookTimerRef.current) clearTimeout(lookTimerRef.current);
      lookTimerRef.current = setTimeout(() => setLook({ x: 0, y: 0 }), 1500);
    };

    target.addEventListener('mousemove', onMouseMove, { passive: true });
    target.addEventListener('touchmove', onTouchMove, { passive: true });
    target.addEventListener('mouseleave', onLeave);
    target.addEventListener('touchend', onLeave);
    return () => {
      target.removeEventListener('mousemove', onMouseMove);
      target.removeEventListener('touchmove', onTouchMove);
      target.removeEventListener('mouseleave', onLeave);
      target.removeEventListener('touchend', onLeave);
      if (raf) cancelAnimationFrame(raf);
      if (lookTimerRef.current) clearTimeout(lookTimerRef.current);
    };
  }, [pointerRef]);

  // ── Lời chào khi vào: vẫy tay + câu chào + giọng đọc. Thay cho phản ứng chạm-bất-kỳ cũ
  // (nhãn "đang vẫy tay" + Web Speech của trình duyệt đọc tiếng Việt rất tệ).
  const [reactionLabel, setReactionLabel] = useState<string | null>(null);
  const [gesture, setGesture] = useState<AvatarGesture | null>(null);
  const greetedRef = useRef(false);
  const labelTimerRef = useRef<NodeJS.Timeout | null>(null);
  const retryGreetRef = useRef<(() => void) | null>(null);

  useEffect(() => () => {
    if (labelTimerRef.current) clearTimeout(labelTimerRef.current);
    if (retryGreetRef.current) {
      window.removeEventListener('pointerdown', retryGreetRef.current);
      window.removeEventListener('keydown', retryGreetRef.current);
    }
  }, []);

  const playGesture = useCallback((name: AvatarGesture['name']) => {
    setGesture((g) => ({ name, id: (g?.id ?? 0) + 1 }));
  }, []);

  const greet = useCallback(() => {
    if (greetedRef.current) return;
    greetedRef.current = true;
    setReactionLabel(tc.greetingSpeech);
    if (labelTimerRef.current) clearTimeout(labelTimerRef.current);
    labelTimerRef.current = setTimeout(() => setReactionLabel(null), 5000);

    const url = `/audio/greeting-${language === 'en' ? 'en' : 'vi'}.mp3`;
    void playSpeechUrl('greeting', url).then((ok) => {
      if (ok) return;
      // Trình duyệt chặn autoplay (vào thẳng bằng link, chưa click gì) ⇒ chào ở thao tác đầu tiên.
      const retry = () => {
        window.removeEventListener('pointerdown', retry);
        window.removeEventListener('keydown', retry);
        retryGreetRef.current = null;
        void playSpeechUrl('greeting', url);
      };
      retryGreetRef.current = retry;
      window.addEventListener('pointerdown', retry);
      window.addEventListener('keydown', retry);
    });
  }, [tc, language]);

  // Vẫy tay chào khi model vừa tải xong (đổi búp bê thì chỉ vẫy, không đọc lại).
  const handleLoaded = useCallback(() => {
    setLoadedKey(modelKey);
    onAvatarLoaded?.();
    setTimeout(() => { playGesture('hello'); greet(); }, 450);
  }, [modelKey, onAvatarLoaded, playGesture, greet]);

  // ── Visual scale: if external animTag is 'talking', show that label.
  const externalReaction = animTag === 'talking' && !reactionLabel
    ? tc.reactReplying
    : reactionLabel;

  // DEBUG tạm — bỏ
  // console.log('[AvatarStage] render animTag=', animTag);
  // useEffect(() => {
  //   console.log('[AvatarStage] useEffect animTag changed to', animTag);
  // }, [animTag]);

  return (
    <div
      ref={stageRef}
      className={
        position === 'floating'
          ? 'hidden md:block fixed bottom-[110px] right-2 z-30 cursor-pointer select-none ' +
            'md:w-[260px] md:h-[420px] lg:w-[290px] lg:h-[470px]'
          : position === 'fullscreen'
          ? 'absolute inset-0 z-10 flex items-center justify-center cursor-pointer select-none ' +
            'pointer-events-none'
          : 'relative w-full h-full cursor-pointer select-none'
      }
      aria-label={tc.avatarLabel}
      data-testid="avatar-stage"
    >
      <div className={position === 'fullscreen' ? 'pointer-events-auto w-full h-full relative' : 'contents'}>
      {/* Vầng nắng sau lưng nhân vật: đĩa vàng như vành nón + vòng hồng thở nhẹ */}
      <div aria-hidden="true" className="absolute inset-0 flex items-start justify-center pointer-events-none">
        <div className={'relative aspect-square rounded-full mai-halo ' +
          (position === 'fullscreen' ? 'mt-[12vh] w-[min(66vh,88vw)]' : 'mt-[8%] w-[80%]')}>
          <div className="absolute inset-0 rounded-full dark:opacity-45"
               style={{ background: 'radial-gradient(circle, rgba(255,243,209,0.95) 0%, rgba(239,199,94,0.38) 46%, rgba(244,196,214,0.18) 64%, transparent 72%)' }} />
          <div className="absolute inset-[14%] rounded-full border border-vang-non/40 dark:border-vang-non/25" />
          <div className="absolute inset-[4%] rounded-full border border-dashed border-hong-phan/60 dark:border-hong-phan/25 mai-halo-spin" />
        </div>
      </div>

      <AvatarRenderer
        key={modelKey}
        modelUrl={modelUrl}
        lipsSyncEngine={null}
        animationTag={animTag}
        onAvatarLoaded={handleLoaded}
        gesture={gesture}
        lookX={look.x}
        lookY={look.y}
        /* nangtam.glb cao ~1.84 đơn vị, gốc ở chân — các số dưới đặt cả người trong khung. */
        modelScale={(compact ? 1.2 : 1.6) * scaleFactor}
        modelPositionY={(compact ? -1.15 : position === 'fullscreen' ? -1.25 : -1.5) + offsetY}
        cameraDistance={compact ? 3.2 : position === 'fullscreen' ? 4.8 : cameraDistance}
      />

      {/* V-32.9: hot-zones cho phụ kiện (mũ / áo / dây đeo). Hiện chỉ khi parent
          truyền onAccessoryTap (CompanionPanel mounts handler).
          V-32.9b: forward accessoryHintsActive để V-32.9b render hint dots khi idle. */}
      {onAccessoryTap && (
        <AccessoryHotZones
          language={language}
          enabled={!loadingModel && !!active}
          onTap={onAccessoryTap}
          showHints={accessoryHintsActive}
        />
      )}

      {/* V12: đang tải model của búp bê vừa chọn */}
      {loadingModel && active && (
        <div role="status" className="absolute inset-0 z-[5] flex items-center justify-center bg-white/30 backdrop-blur-[2px] pointer-events-none dark:bg-black/20">
          <span className="flex items-center gap-2 rounded-full bg-white/85 px-3 py-1.5 text-sm text-muc shadow-sm dark:bg-[#2A2320]/85 dark:text-kem">
            <span className="h-4 w-4 rounded-full border-2 border-hong-phan border-t-hong-sen animate-spin" aria-hidden="true" />
            {format(tr(language).dollSwitcher.loading, { name: activeName })}
          </span>
        </div>
      )}

      {/* Nhãn phía trên nhân vật: câu chào / "đang trả lời" */}
      {externalReaction && (
        <div
          key={externalReaction}
          className={'absolute left-1/2 -translate-x-1/2 ' + (position === 'fullscreen' ? 'top-[8vh]' : 'top-2') + `
                     px-3.5 py-1 rounded-full bg-kem/95 dark:bg-[#2A2320]/90 backdrop-blur
                     border border-hong-phan text-hong-sen dark:text-hong-phan
                     font-hand text-base leading-6 shadow-sm
                     animate-[slide-up_240ms_ease-out] pointer-events-none
                     max-w-[90vw] w-max text-center`}
        >
          {externalReaction}
        </div>
      )}

      </div>
    </div>
  );
}
