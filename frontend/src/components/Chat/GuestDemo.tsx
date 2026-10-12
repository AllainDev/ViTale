'use client';

import { useState, useEffect } from 'react';
import { Sparkles } from 'lucide-react';
import { useChat } from '../../context/ChatContext';
import { useLanguage } from '../../context/LanguageContext';
import { DEMO_ANSWERS, DEMO_CHATS } from '../../content/demoChat';
import { getTranslation } from '../../lib/i18n';
import { track } from '../../lib/analytics';
import { ALL_ACCESSORY_KEYS, getAccessoryDisplay } from '../../lib/accessoryStories';

const DEMO_USED_KEY = 'vitale:guestDemoUsed';

const chip = 'flex min-h-9 shrink-0 items-center gap-1.5 rounded-full px-3 py-1.5 text-xs text-muc ' +
  'shadow-[0_4px_12px_-6px_rgba(184,58,114,0.4)] touch-manipulation disabled:opacity-50 disabled:cursor-not-allowed';

/**
 * Hàng chip ngay trên ô nhập: 2 chip phụ kiện (nón / áo — ai cũng bấm được, đọc thẳng KB, không tính lượt)
 * + 3 chip demo trả lời soạn sẵn cho khách chưa đăng nhập (khách không hỏi AI thật).
 */
export function GuestDemo() {
  const { language, sendMessage, isStreaming, quota, askAboutAccessory } = useChat();
  const { language: siteLanguage } = useLanguage();
  const t = getTranslation(siteLanguage);
  const [used, setUsed] = useState<Set<number>>(new Set());

  useEffect(() => {
    try {
      const raw = sessionStorage.getItem(DEMO_USED_KEY);
      // eslint-disable-next-line react-hooks/set-state-in-effect -- sessionStorage chỉ đọc được sau khi mount
      if (raw) setUsed(new Set(JSON.parse(raw) as number[]));
    } catch { /* private mode */ }
  }, []);

  const pick = async (i: number) => {
    if (used.has(i) || isStreaming) return;
    const next = new Set(used); next.add(i);
    track('demo_question');
    setUsed(next);
    try { sessionStorage.setItem(DEMO_USED_KEY, JSON.stringify([...next])); } catch { /* private mode */ }
    const question = DEMO_CHATS[i][language === 'en' ? 'en' : 'vi'];
    const answer = DEMO_ANSWERS[i][language === 'en' ? 'en' : 'vi'];
    await sendMessage(question, answer);
  };

  // V3-024: thành viên đã có chip gợi ý thật ở khung chat (CompanionChatOverlay) — chỉ khách (hoặc chưa biết quota) mới thấy 3 chip demo.
  const showDemo = !quota || quota.mode === 'guest_demo';

  return (
    // Cùng cột với khung chat + ô nhập (max-w-2xl, căn giữa).
    <div className="mx-auto w-full max-w-2xl px-3 sm:px-4">
      <div role="group" aria-label={t.chat?.demoTitle ?? 'Câu hỏi gợi ý'}
        // Điện thoại: 1 hàng vuốt ngang (không chiếm nửa màn hình che nhân vật); sm+: xuống dòng.
        className="-mx-3 flex gap-2 overflow-x-auto px-3 pb-2 [scrollbar-width:none] sm:mx-0 sm:flex-wrap sm:justify-center sm:overflow-visible sm:px-0">
        {ALL_ACCESSORY_KEYS.map((key) => (
          <button key={key} type="button" data-testid={`accessory-chip-${key}`}
            onClick={() => { if (!isStreaming) void askAboutAccessory(key); }}
            disabled={isStreaming}
            className={chip + ' border border-vang-non/70 bg-vang-nhat font-semibold hover:bg-vang-non'}>
            <span aria-hidden="true">{key === 'nonBaTam' ? '👒' : '👘'}</span>
            <span className="whitespace-nowrap">{getAccessoryDisplay(key, language)}</span>
          </button>
        ))}
        {showDemo && DEMO_CHATS.map((qa, i) => {
          const label = qa[language === 'en' ? 'en' : 'vi'];
          return (
            <button
              key={i}
              type="button"
              onClick={() => { void pick(i); }}
              disabled={used.has(i) || isStreaming}
              aria-label={label}
              className={chip + ' bg-white hover:bg-hong-nhat'}
            >
              <Sparkles className="h-3.5 w-3.5 text-hong-sen" aria-hidden="true" />
              <span className="whitespace-nowrap text-left sm:line-clamp-2 sm:whitespace-normal">{label}</span>
            </button>
          );
        })}
      </div>
    </div>
  );
}
