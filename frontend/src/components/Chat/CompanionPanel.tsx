'use client';
import { useEffect, useRef, useState, useCallback, useSyncExternalStore } from 'react';
import { useChat } from '@/context/ChatContext';
import { tr } from '../../lib/i18n';
import { AnimatedBackground } from './AnimatedBackground';
import { AvatarStage } from './AvatarStage';
import { CompanionTopBar } from './CompanionTopBar';
import { CompanionChatOverlay } from './CompanionChatOverlay';
import { CompanionInput } from './CompanionInput';
import { GuestDemo } from './GuestDemo';
import { PendingQuestionCard } from './PendingQuestionCard';
import { ChatHistoryDrawer } from './ChatHistoryDrawer';
import { GuestQuotaBanner } from './GuestQuotaBanner';
import { GuestLockOverlay } from './GuestLockOverlay';
import { ActiveDollProvider } from '@/context/ActiveDollContext';
import { track } from '@/lib/analytics';
import { useIdleTimer } from '@/hooks/useIdleTimer';
import { isSpeechPlaying, subscribeSpeech } from '@/lib/tts';
import type { AccessoryKey } from '@/lib/accessoryStories';

interface CompanionPanelProps {
  onHistoryToggle?: () => void; // optional now — panel manages its own drawer
}

/** V12: búp bê đang chọn chỉ cần trong Trợ lý 3D ⇒ provider đặt ở đây (không ở Canvas). */
export function CompanionPanel(props: CompanionPanelProps = {}) {
  return (
    <ActiveDollProvider>
      <CompanionPanelInner {...props} />
    </ActiveDollProvider>
  );
}

function CompanionPanelInner(_props: CompanionPanelProps) {
  const { sendMessage, isSpeaking, quota, isStreaming, askAboutAccessory, accessoryHintDismissed, pendingQuestion, language } = useChat();
  const captureRef = useRef<HTMLDivElement>(null);
  const [isHistoryOpen, setIsHistoryOpen] = useState(false);
  const [lockOpen, setLockOpen] = useState(false);

  // V-32.9b: after 30s no user activity → suggest the new tap-on-accessory feature
  // by lighting hint dots on each hot-zone. Hook catches pointer/keyboard events
  // from any subtree (capture-phase listener on document).
  const { isIdle } = useIdleTimer(30_000);
  const showAccessoryHints = isIdle && !accessoryHintDismissed && !isStreaming;

  // Avatar lip-sync chỉ chạy khi model thực sự sinh content (isSpeaking).
  // Khi đang reasoning (isReasoning), avatar giữ idle — tránh "mấp máy miệng"
  // trong lúc model chưa có câu trả lời (fix bug F3).
  // Nút loa đang phát giọng đọc ⇒ avatar cũng mấp máy miệng.
  const ttsPlaying = useSyncExternalStore(subscribeSpeech, isSpeechPlaying, () => false);
  const avatarAnim = isSpeaking || ttsPlaying ? 'talking' : 'idle';
  useEffect(() => { track('guide_open'); }, []);

  // Điện thoại: màn trợ lý cao vừa khít màn hình, không có gì để cuộn. Bàn phím mở ⇒ trình duyệt đẩy trang lên cho thấy ô nhập,
  // đóng bàn phím thì iPhone / vài WebView (Zalo, Facebook) để nguyên chỗ lệch ⇒ trang "tụt". Đóng bàn phím ⇒ đưa trang về đầu.
  // html.chat-screen (globals.css): tắt kéo-để-tải-lại / nảy cả trang khi vuốt trên nhân vật.
  useEffect(() => {
    const root = document.documentElement;
    root.classList.add('chat-screen');
    let timer: ReturnType<typeof setTimeout> | undefined;
    const reset = () => {
      clearTimeout(timer);
      timer = setTimeout(() => {
        const el = document.activeElement;
        if (el instanceof HTMLInputElement || el instanceof HTMLTextAreaElement) return; // bàn phím vẫn mở
        if (root.scrollHeight > window.innerHeight + 1) return; // màn thấp (xoay ngang) cần cuộn thật
        if (window.scrollY !== 0 || (window.visualViewport?.offsetTop ?? 0) !== 0) window.scrollTo(0, 0);
      }, 300); // chờ bàn phím thu xong
    };
    document.addEventListener('focusout', reset);
    window.visualViewport?.addEventListener('resize', reset);
    return () => {
      clearTimeout(timer);
      root.classList.remove('chat-screen');
      document.removeEventListener('focusout', reset);
      window.visualViewport?.removeEventListener('resize', reset);
    };
  }, []);

  // V-32.9: Khi user chạm vào hot-zone phụ kiện → gọi askAboutAccessory.
  // Có isStreaming guard bên trong sendMessage, không cần check thêm ở đây.
  // askAboutAccessory tự dismiss hint dot trong ChatContext (V-32.9b).
  const handleAccessoryTap = useCallback(
    (key: AccessoryKey) => {
      if (isStreaming) return; // safety: skip nếu chat đang stream
      void askAboutAccessory(key);
    },
    [isStreaming, askAboutAccessory],
  );

  return (
    <div
      ref={captureRef}
      className="relative w-full h-full overflow-hidden"
      data-testid="companion-panel"
      data-own-dark
    >
      <AnimatedBackground />

      {/* Cô gái Quan họ 3D ở giữa màn hình, khung chat đè lên */}
      <AvatarStage
        animTag={avatarAnim}
        onAvatarLoaded={() => { /* no-op */ }}
        pointerRef={captureRef}
        onAccessoryTap={handleAccessoryTap}
        accessoryHintsActive={showAccessoryHints}
        position="fullscreen"
        paused={lockOpen}
      />

      {/* Overlays */}
      <CompanionTopBar onHistoryClick={() => setIsHistoryOpen(true)} />

      {/* Cột đáy bắt đầu ngay dưới cổ áo (nhân vật đứng yên theo chiều cao khung, fov dọc cố định ⇒ % đúng cả điện thoại lẫn PC):
          khung chat co lại + cuộn trong phần còn lại, chip demo + ô nhập luôn ở đáy. */}
      <div className="absolute top-[50%] bottom-0 left-0 right-0 z-30 flex flex-col justify-end pointer-events-none [&>*]:pointer-events-auto">
        <CompanionChatOverlay onSuggestionClick={(s) => sendMessage(s)} />
        <div className="shrink-0">
          <GuestDemo />
          <PendingQuestionCard />
          {/* V4-05: khách quay lại mà chưa đăng nhập ⇒ câu chờ điền sẵn trong ô nhập (không hiện thẻ). */}
          <CompanionInput onSend={(text) => sendMessage(text)}
            initialValue={quota?.mode === 'guest_demo' ? pendingQuestion ?? undefined : undefined} />
        </div>
      </div>

      {/* Sticker Nàng Tấm cầm QR vitale.com.vn: chỉ máy tính (≥ xl, hai bên cột chat còn trống) — khách quét để mở trên điện thoại;
          điện thoại đang ở sẵn trang nên ẩn. Góc trên trái, ngay dưới nút menu (thanh trên cao h-16). */}
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img
        src="/stickers/tam-qr.webp"
        alt={tr(language).chat.qrStickerAlt}
        width={600}
        height={600}
        loading="lazy"
        draggable={false}
        className="hidden xl:block absolute top-20 left-6 z-40 w-44 2xl:w-52 h-auto select-none drop-shadow-xl origin-top-left transition-transform duration-300 hover:scale-150"
      />

      {/* Chat history drawer (Gemini/GPT style) */}
      <GuestQuotaBanner />

      <GuestLockOverlay onOpenChange={setLockOpen} />

      <ChatHistoryDrawer
        isOpen={isHistoryOpen}
        onClose={() => setIsHistoryOpen(false)}
      />
    </div>
  );
}