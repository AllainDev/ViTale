'use client';

import { useState, useEffect } from 'react';
import { Lock, Sparkles } from 'lucide-react';
import { pathFor } from '../../lib/routes';
import { useChat } from '../../context/ChatContext';
import { useLanguage } from '../../context/LanguageContext';
import { DEMO_ANSWERS, DEMO_CHATS } from '../../content/demoChat';
import { keepName } from './keepName';
import { getTranslation } from '../../lib/i18n';
import { track } from '../../lib/analytics';

// v2: thêm chip "Nàng Tấm làm được gì?" ở đầu ⇒ chỉ số đổi, khoá cũ trỏ sai chip.
const DEMO_USED_KEY = 'vitale:guestDemoUsed2';
/** Chủ dự án 10/11: khách hỏi tối đa 3 câu soạn sẵn (trong 4 chip), sau đó phải đăng nhập. */
export const GUEST_DEMO_LIMIT = 3;

const chip = 'flex min-h-9 shrink-0 items-center gap-1.5 rounded-full px-3 py-1.5 text-xs text-muc ' +
  'shadow-[0_4px_12px_-6px_rgba(184,58,114,0.4)] touch-manipulation disabled:opacity-50 disabled:cursor-not-allowed';

/**
 * Khách chưa đăng nhập: thanh đếm lượt hỏi thật (theo IP) + chip demo trả lời soạn sẵn (không tốn lượt).
 * Hỏi về nón / áo: chạm chấm vàng trên người nhân vật (AccessoryHotZones).
 */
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
    if (used.has(i) || used.size >= GUEST_DEMO_LIMIT || isStreaming) return;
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
  if (!showDemo) return null;
  const loginHref = () => `${pathFor(siteLanguage, 'auth')}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search)}`;

  return (
    // Cùng cột với khung chat + ô nhập (max-w-2xl, căn giữa).
    <div className="mx-auto w-full max-w-2xl px-3 sm:px-4">
      {quota?.limit != null && (
        // Khách: còn lượt ⇒ đếm câu + mời đăng nhập; hết lượt ⇒ mời đăng nhập (ô nhập vẫn gõ được, Enter ⇒ sang đăng nhập).
        <div role="status" aria-live="polite" data-testid="guest-quota-bar"
             className="mb-2 flex items-center gap-2.5 rounded-2xl border border-white/60 bg-white/75 py-1.5 pl-3 pr-1.5 text-xs text-muc backdrop-blur-md sm:text-sm dark:border-white/10 dark:bg-[#2A2320]/75 dark:text-kem">
          {quota.locked
            ? <Lock className="h-4 w-4 shrink-0 text-nau-go dark:text-kem/70" strokeWidth={1.5} aria-hidden="true" />
            : <Sparkles className="h-4 w-4 shrink-0 text-hong-sen" aria-hidden="true" />}
          <span className="flex-1 leading-snug">
            {quota.locked
              ? t.chat.guestLimitReached.replace('{total}', String(quota.limit))
              : t.chat.guestRemaining.replace('{n}', String(quota.remaining ?? 0)).replace('{total}', String(quota.limit))}
          </span>
          <button type="button" onClick={() => window.location.assign(loginHref())}
            className={'min-h-11 shrink-0 rounded-full px-4 font-semibold focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen ' +
              (quota.locked
                ? 'bg-vang-non text-muc hover:bg-[#F2D27A]'
                : 'border border-hong-phan bg-white/80 text-hong-sen hover:bg-hong-nhat dark:bg-transparent dark:text-hong-phan')}>
            {t.chat.signIn}
          </button>
        </div>
      )}
      <div role="group" aria-label={t.chat?.demoTitle ?? 'Câu hỏi gợi ý'}
        // Điện thoại: 1 hàng vuốt ngang (không chiếm nửa màn hình che nhân vật); sm+: xuống dòng.
        className="-mx-3 flex gap-2 overflow-x-auto px-3 pb-2 [scrollbar-width:none] sm:mx-0 sm:flex-wrap sm:justify-center sm:overflow-visible sm:px-0">
        {DEMO_CHATS.map((qa, i) => {
          const label = qa[language === 'en' ? 'en' : 'vi'];
          return (
            <button
              key={i}
              type="button"
              onClick={() => { void pick(i); }}
              disabled={used.has(i) || used.size >= GUEST_DEMO_LIMIT || isStreaming}
              aria-label={label}
              className={chip + ' bg-white hover:bg-hong-nhat'}
            >
              <Sparkles className="h-3.5 w-3.5 text-hong-sen" aria-hidden="true" />
              <span className="whitespace-nowrap text-left sm:line-clamp-2 sm:whitespace-normal">{keepName(label)}</span>
            </button>
          );
        })}
      </div>
    </div>
  );
}
