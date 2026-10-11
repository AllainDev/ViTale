'use client';
import { useEffect, useRef, useState, useCallback, useSyncExternalStore } from 'react';
import { useChat } from '@/context/ChatContext';
import { AnimatedBackground } from './AnimatedBackground';
import { AvatarStage } from './AvatarStage';
import { CompanionTopBar } from './CompanionTopBar';
import { CompanionChatOverlay } from './CompanionChatOverlay';
import { CompanionControls } from './CompanionControls';
import { CompanionInput } from './CompanionInput';
import { GuestDemo } from './GuestDemo';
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
  const { sendMessage, isSpeaking, quota, isStreaming, askAboutAccessory, accessoryHintDismissed } = useChat();
  const captureRef = useRef<HTMLDivElement>(null);
  const [voiceTranscript, setVoiceTranscript] = useState('');
  const [isHistoryOpen, setIsHistoryOpen] = useState(false);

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
      />

      {/* Overlays */}
      <CompanionTopBar onHistoryClick={() => setIsHistoryOpen(true)} />

      {/* Nút mic / chụp / chia sẻ: cột dọc bên phải, không chồng lên khung chat */}
      <div className="absolute right-3 sm:right-5 top-20 sm:top-[38%] sm:-translate-y-1/2 z-25">
        <CompanionControls
          onTranscript={(t) => setVoiceTranscript(t)}
          targetRef={captureRef}
        />
      </div>

      {/* V3-024: khung chat neo ngay trên chip demo + ô nhập (bottom-full) ⇒ không chồng nhau dù chip xuống dòng / có banner khoá */}
      <div className="absolute bottom-0 left-0 right-0 z-30">
        <CompanionChatOverlay onSuggestionClick={(s) => sendMessage(s)} />
        <GuestDemo />
        <CompanionInput
          onSend={(text) => sendMessage(text)}
          initialValue={voiceTranscript}
        />
      </div>

      {/* Chat history drawer (Gemini/GPT style) */}
      <GuestQuotaBanner />

      <GuestLockOverlay />

      <ChatHistoryDrawer
        isOpen={isHistoryOpen}
        onClose={() => setIsHistoryOpen(false)}
      />
    </div>
  );
}