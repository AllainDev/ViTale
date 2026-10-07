'use client';

import { useState, useEffect } from 'react';
import { Sparkles } from 'lucide-react';
import { useChat } from '../../context/ChatContext';
import { useLanguage } from '../../context/LanguageContext';
import { DEMO_ANSWERS, DEMO_CHATS } from '../../content/demoChat';
import { getTranslation } from '../../lib/i18n';

const DEMO_USED_KEY = 'vitale:guestDemoUsed';

/** V3-08: khách chưa đăng nhập thấy 3 chip câu hỏi. Bấm chip ⇒ bong bóng khách + trả lời soạn sẵn hiện dần. */
export function GuestDemo() {
  const { language, sendMessage, isStreaming } = useChat();
  const { language: siteLanguage } = useLanguage();
  const t = getTranslation(siteLanguage);
  const [used, setUsed] = useState<Set<number>>(new Set());

  useEffect(() => {
    try {
      const raw = sessionStorage.getItem(DEMO_USED_KEY);
      if (raw) setUsed(new Set(JSON.parse(raw) as number[]));
    } catch { /* private mode */ }
  }, []);

  const pick = async (i: number) => {
    if (used.has(i) || isStreaming) return;
    const next = new Set(used); next.add(i);
    setUsed(next);
    try { sessionStorage.setItem(DEMO_USED_KEY, JSON.stringify([...next])); } catch { /* private mode */ }
    const question = DEMO_CHATS[i][language === 'en' ? 'en' : 'vi'];
    const answer = DEMO_ANSWERS[i][language === 'en' ? 'en' : 'vi'];
    await sendMessage(question, answer);
  };

  return (
    <div role="group" aria-label={t.chat?.demoTitle ?? 'Câu hỏi gợi ý'}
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
    </div>
  );
}