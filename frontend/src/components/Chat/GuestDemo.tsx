'use client';

import { useState, useEffect } from 'react';
import { Lock, Sparkles } from 'lucide-react';
import { pathFor } from '../../lib/routes';
import { useChat } from '../../context/ChatContext';
import { useLanguage } from '../../context/LanguageContext';
import { DEMO_ANSWERS, DEMO_CHATS } from '../../content/demoChat';
import { getTranslation } from '../../lib/i18n';
import { track } from '../../lib/analytics';

const DEMO_USED_KEY = 'vitale:guestDemoUsed';

/** V3-08: khách chưa đăng nhập thấy 3 chip câu hỏi. Bấm chip ⇒ bong bóng khách + trả lời soạn sẵn hiện dần. */
export function GuestDemo() {
  const { language, sendMessage, isStreaming, quota } = useChat();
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

  const isGuest = quota?.mode === 'guest_demo';
  // V3-024: thành viên đã có chip gợi ý thật ở khung chat (CompanionChatOverlay) — chỉ khách (hoặc chưa biết quota) mới thấy 3 chip demo.
  const showDemo = !quota || isGuest;
  const loginHref = () => `${pathFor(siteLanguage, 'auth')}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search)}`;

  return (
    <>
    {isGuest && (
      // V3-15: màn khoá của khách — không chặn 3 câu demo, chỉ nói rõ cần đăng nhập để trò chuyện thật.
      <div className="mx-3 mb-2 flex items-center gap-3 rounded-2xl sm:mx-auto sm:max-w-md border border-white/60 bg-white/70 px-3 py-2 text-sm text-muc backdrop-blur-md dark:border-white/10 dark:bg-[#2A2320]/75 dark:text-kem">
        <Lock className="h-4 w-4 shrink-0 text-nau-go dark:text-kem/70" strokeWidth={1.25} aria-hidden="true" />
        <span className="flex-1">{t.chat.loginToChat}</span>
        <button type="button" onClick={() => window.location.assign(loginHref())}
          className="min-h-11 shrink-0 rounded-full bg-vang-non px-4 font-semibold text-muc hover:bg-[#F2D27A] focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
          {t.chat.signIn}
        </button>
      </div>
    )}
    {showDemo && <div role="group" aria-label={t.chat?.demoTitle ?? 'Câu hỏi gợi ý'}
         className="flex flex-wrap gap-2 px-3 pb-2">
      {DEMO_CHATS.map((qa, i) => {
        const consumed = used.has(i);
        const label = qa[language === 'en' ? 'en' : 'vi'];
        return (
          <button
            key={i}
            type="button"
            onClick={() => { void pick(i); }}
            disabled={consumed || isStreaming}
            aria-label={label}
            className="flex items-center gap-1.5 rounded-full bg-white px-3 py-1.5 text-xs text-muc
                       shadow-[0_4px_12px_-6px_rgba(184,58,114,0.4)] hover:bg-hong-nhat
                       disabled:opacity-50 disabled:cursor-not-allowed"
          >
            <Sparkles className="h-3.5 w-3.5 text-hong-sen" aria-hidden="true" />
            <span className="line-clamp-2 text-left">{label}</span>
          </button>
        );
      })}
    </div>}
    </>
  );
}