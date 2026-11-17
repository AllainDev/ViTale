'use client';
import { tr } from '../../lib/i18n';
import { useEffect, useRef, useSyncExternalStore } from 'react';
import ReactMarkdown from 'react-markdown';
import { useChat } from '@/context/ChatContext';
import { useTypewriter } from '@/hooks/useTypewriter';
import { isVoiceBudgetExhausted, setSpeechEnabled, stopSpeech, subscribeSpeech } from '@/lib/tts';
import { preprocessTables } from './markdownTable';
import { TableRenderer, looksLikeTable, splitAroundTable } from './TableRenderer';
import { DishGallery, splitDishImages } from './DishImages';
import { Sparkles } from 'lucide-react';
import { ABOUT_TAM_ANSWER, ABOUT_TAM_CHAT } from '../../content/demoChat';
import { keepName } from './keepName';

interface CompanionChatOverlayProps {
  onSuggestionClick: (suggestion: string) => void;
}

/** Reusable Markdown renderer with our styling. */
function MarkdownContent({ content }: { content: string }) {
  if (!content.trim()) return null;
  return (
    <ReactMarkdown
      components={{
        p: ({ children }) => <p className="mb-2 last:mb-0 leading-relaxed">{keepName(children)}</p>,
        strong: ({ children }) => <strong className="font-bold text-muc dark:text-kem">{keepName(children)}</strong>,
        em: ({ children }) => <em className="italic">{keepName(children)}</em>,
        a: ({ href, children }) => (
          <a href={href} target="_blank" rel="noopener noreferrer"
             className="text-hong-sen dark:text-hong-phan underline underline-offset-2 hover:opacity-80 break-all">
            {children}
          </a>
        ),
        ul: ({ children }) => <ul className="list-disc ml-4 mb-2 space-y-0.5">{children}</ul>,
        ol: ({ children }) => <ol className="list-decimal ml-4 mb-2 space-y-0.5">{children}</ol>,
        li: ({ children }) => <li>{keepName(children)}</li>,
        code: ({ children }) => (
          <code className="px-1 py-0.5 rounded bg-giay-do-dam dark:bg-white/10 text-xs font-mono">{children}</code>
        ),
        pre: ({ children }) => (
          <pre className="my-2 p-2 rounded bg-giay-do-dam dark:bg-black/30 text-xs font-mono overflow-x-auto">{children}</pre>
        ),
        h1: ({ children }) => <h1 className="text-base font-bold mb-2 mt-1">{keepName(children)}</h1>,
        h2: ({ children }) => <h2 className="text-sm font-bold mb-1.5 mt-1">{keepName(children)}</h2>,
        h3: ({ children }) => <h3 className="text-sm font-semibold mb-1 mt-1">{keepName(children)}</h3>,
        blockquote: ({ children }) => (
          <blockquote className="border-l-2 border-vang-non pl-3 my-2 italic text-chu-phu dark:text-kem/80">
            {children}
          </blockquote>
        ),
        hr: () => <hr className="my-3 border-hong-phan/60 dark:border-white/15" />,
      }}
    >
      {content}
    </ReactMarkdown>
  );
}

/** Render content that contains a table: split into intro + table + closing. */
function TableOrSplitContent({ content }: { content: string }) {
  const parts = splitAroundTable(content);

  return (
    <div>
      {parts.before && <MarkdownContent content={parts.before} />}
      {parts.table && <TableRenderer headers={parts.table.headers} rows={parts.table.rows} />}
      {parts.after && <MarkdownContent content={parts.after} />}
    </div>
  );
}

/** Câu trả lời của Mai: gõ dần nếu sinh ra cho câu hỏi vừa gửi, lịch sử thì hiện ngay. */
// Thẻ action ([POINT]...) chỉ để điều khiển avatar — không hiển thị. Nhánh sau bỏ thẻ đang gõ dở ở cuối ("[PO").
const ACTION_TAGS = /\s*\[(WAVE|SMILE|NOD|POINT|BOW|DANCE)\]|\s*\[[A-Z]{0,5}$/g;
// Dòng "Nguồn: …" / "Source: …" (bài chấm vàng nón / áo, model đôi khi tự ghi) — dữ liệu cào, không cần hiện nguồn.
const SOURCE_LINES = /\n*^[ \t]*(?:Nguồn|Sources?)\s*:[^\n]*$/gimu;

function AssistantContent({ content, animate }: { content: string; animate: boolean }) {
  // Chữ không chờ giọng đọc (chủ dự án 05/11): gõ ra như thường, giọng đọc song song.
  const raw = useTypewriter(content, animate);
  // Dòng ảnh món (🍽) hiện thành hàng ảnh khi đã gõ xong — đang gõ thì ẩn, không lộ markdown thô.
  const { text, images } = splitDishImages(raw.replace(ACTION_TAGS, '').replace(SOURCE_LINES, ''), raw.length < content.length);
  const typed = text;
  // Chưa có chữ (đang chờ stream) ⇒ ba chấm trong bubble (không để bubble trống rồi chữ bật ra).
  if (!typed.trim()) return <ThinkingDots />;
  // Chữ đậm đang gõ dở ("**Hà N") ⇒ đóng tạm để không hiện dấu ** rồi bật thành chữ đậm.
  const shown = preprocessTables((typed.match(/\*\*/g)?.length ?? 0) % 2 ? typed + '**' : typed);
  return (
    <>
      {looksLikeTable(shown) ? <TableOrSplitContent content={shown} /> : <MarkdownContent content={shown} />}
      <DishGallery images={images} />
    </>
  );
}

/** V4-07: câu trả lời gặp hết trần giọng đọc ⇒ 1 dòng nhỏ (chữ vẫn hiện đủ). */
function VoiceLimitNote({ id, text }: { id: string; text: string }) {
  const hit = useSyncExternalStore(subscribeSpeech, () => isVoiceBudgetExhausted(id), () => false);
  if (!hit) return null;
  return <p role="status" className="mt-1.5 text-xs text-chu-phu dark:text-kem/70">{text}</p>;
}

function ThinkingDots() {
  return (
    <span className="flex h-5 items-center gap-1" aria-hidden="true">
      <span className="w-1.5 h-1.5 bg-hong-sen rounded-full animate-bounce" style={{ animationDelay: '0ms' }} />
      <span className="w-1.5 h-1.5 bg-vang-non rounded-full animate-bounce" style={{ animationDelay: '150ms' }} />
      <span className="w-1.5 h-1.5 bg-xanh-ngoc rounded-full animate-bounce" style={{ animationDelay: '300ms' }} />
    </span>
  );
}

export function CompanionChatOverlay({ onSuggestionClick }: CompanionChatOverlayProps) {
  const { messages, isStreaming, language, quota, sendMessage } = useChat();
  // V3-024: khách (hoặc chưa biết quota) đã có 3 chip demo của GuestDemo ở đáy khung — chỉ thành viên mới thấy chip gợi ý,
  // tránh 2 hàng chip chồng nhau (bấm gợi ý khi là khách còn bị 401).
  const showSuggestions = !!quota && quota.mode !== 'guest_demo';
  const scrollRef = useRef<HTMLDivElement>(null);

  // Auto-scroll to bottom on new message
  useEffect(() => {
    if (scrollRef.current && typeof scrollRef.current.scrollTo === 'function') {
      scrollRef.current.scrollTo({
        top: scrollRef.current.scrollHeight,
        behavior: 'smooth',
      });
    }
  }, [messages.length, isStreaming]);

  // Chỉ đọc khi đang ở màn chat: rời màn (đổi trang) hoặc ẩn tab/app ⇒ thôi đọc; chữ vẫn trả lời nốt ở ChatContext.
  useEffect(() => {
    setSpeechEnabled(true);
    const onHide = () => { if (document.hidden) stopSpeech(); };
    document.addEventListener('visibilitychange', onHide);
    return () => { document.removeEventListener('visibilitychange', onHide); setSpeechEnabled(false); };
  }, []);

  // Chữ gõ dần làm bubble cao lên mà messages.length không đổi ⇒ bám đáy theo kích thước,
  // trừ khi user đã cuộn lên đọc lại.
  const stickRef = useRef(true);
  useEffect(() => {
    const el = scrollRef.current;
    if (!el || typeof ResizeObserver === 'undefined') return;
    const onScroll = () => { stickRef.current = el.scrollHeight - el.scrollTop - el.clientHeight < 40; };
    const ro = new ResizeObserver(() => { if (stickRef.current) el.scrollTop = el.scrollHeight; });
    Array.from(el.children).forEach((c) => ro.observe(c));
    const mo = new MutationObserver(() => { ro.disconnect(); Array.from(el.children).forEach((c) => ro.observe(c)); });
    mo.observe(el, { childList: true });
    el.addEventListener('scroll', onScroll, { passive: true });
    return () => { ro.disconnect(); mo.disconnect(); el.removeEventListener('scroll', onScroll); };
  }, []);

  const isEmpty = messages.length === 0;
  const tc = tr(language).chat;
  const welcome = tc.welcome;
  // Lấy tất cả suggestion1..N có giá trị (dynamic) — hỗ trợ thêm chip sau này
  // mà không cần sửa code ở đây.
  const suggestions = Object.keys(tc)
    .filter((k) => /^suggestion\d+$/.test(k))
    .sort((a, b) => Number(a.slice(10)) - Number(b.slice(10)))
    .map((k) => (tc as Record<string, unknown>)[k])
    .filter((s): s is string => typeof s === 'string' && s.length > 0);

  const assistantBubble =
    'self-start max-w-[92%] sm:max-w-2xl px-4 py-2.5 rounded-2xl rounded-bl-md ' +
    'bg-white/90 dark:bg-[#2A2320]/90 backdrop-blur-md ' +
    'border border-hong-phan/70 dark:border-white/10 ' +
    'shadow-[0_6px_20px_-10px_rgba(113,91,66,0.45)] ' +
    'text-muc dark:text-kem text-sm leading-relaxed mai-bubble-in';
  const userBubble =
    'self-end max-w-[80%] sm:max-w-md px-4 py-2.5 rounded-2xl rounded-br-md ' +
    'bg-hong-sen text-white ' +
    'shadow-[0_6px_18px_-8px_rgba(184,58,114,0.55)] ' +
    'text-sm leading-relaxed whitespace-pre-wrap mai-bubble-in';

  return (
    // Nằm trong cột đáy của CompanionPanel (bắt đầu dưới cổ áo) ⇒ co lại + cuộn khi dài; overscroll-contain: cuộn hết không kéo cả trang.
    <div
      ref={scrollRef}
      className="mx-auto min-h-0 w-full max-w-[95vw] sm:max-w-2xl px-3 sm:px-4 pt-8 pb-2 overflow-y-auto overscroll-contain
                 flex flex-col gap-2.5 mai-fade-top
                 [&::-webkit-scrollbar]:w-1.5
                 [&::-webkit-scrollbar-track]:bg-transparent
                 [&::-webkit-scrollbar-thumb]:bg-hong-phan/70
                 [&::-webkit-scrollbar-thumb]:rounded-full"
    >
      {isEmpty ? (
        <>
          {/* Lời chào */}
          <div data-testid="welcome-bubble" className={assistantBubble + ' max-w-[85%]'}>
            <span className="block font-hand text-lg leading-5 text-hong-sen dark:text-hong-phan mb-0.5">
              <span translate="no">{tc.guideName}</span>
            </span>
            {keepName(welcome)}
          </div>
          {/* Gợi ý câu hỏi */}
          {/* Điện thoại: 1 hàng vuốt ngang (7 chip xếp dọc che hết nhân vật); sm+: xuống dòng. */}
          {showSuggestions && <div className="-mx-3 mt-1 flex gap-2 overflow-x-auto px-3 pb-1 [scrollbar-width:none] sm:mx-0 sm:flex-wrap sm:overflow-visible sm:px-0">
            {/* Chip đầu: Nàng Tấm làm được gì (trả lời soạn sẵn, không tốn lượt hỏi) */}
            <button
              onClick={() => { void sendMessage(ABOUT_TAM_CHAT[language === 'en' ? 'en' : 'vi'], ABOUT_TAM_ANSWER[language === 'en' ? 'en' : 'vi']); }}
              data-testid="about-tam-chip"
              className="mai-bubble-in shrink-0 whitespace-nowrap flex items-center gap-1.5 px-3.5 py-1.5 text-xs font-medium rounded-full
                         bg-white/95 dark:bg-white/10 backdrop-blur
                         border border-hong-sen/50 dark:border-hong-phan/40
                         text-muc dark:text-kem
                         hover:bg-hong-nhat hover:-translate-y-0.5 hover:shadow-md
                         dark:hover:bg-hong-sen/20
                         transition-all duration-200 touch-manipulation
                         focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50"
            >
              <Sparkles className="h-3.5 w-3.5 text-hong-sen" aria-hidden="true" />
              {keepName(ABOUT_TAM_CHAT[language === 'en' ? 'en' : 'vi'])}
            </button>
            {suggestions.map((s, i) => (
              <button
                key={i}
                onClick={() => onSuggestionClick(s)}
                style={{ animationDelay: `${120 + i * 70}ms` }}
                className="mai-bubble-in shrink-0 whitespace-nowrap px-3.5 py-1.5 text-xs font-medium rounded-full
                           bg-vang-nhat/95 dark:bg-white/10 backdrop-blur
                           border border-vang-non/70 dark:border-vang-non/30
                           text-muc dark:text-kem
                           hover:bg-vang-non hover:-translate-y-0.5 hover:shadow-md
                           dark:hover:bg-vang-non/30
                           transition-all duration-200 touch-manipulation
                           focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50"
              >
                {keepName(s)}
              </button>
            ))}
          </div>}
        </>
      ) : (
        messages.map((m, i) => (
          <div
            // Chưa có chữ ⇒ ẩn (ba chấm "đang nghĩ" bên dưới thay) nhưng vẫn mount để gõ dần khi chữ tới.
            hidden={m.role === 'assistant' && !m.content}
            key={m.id}
            data-testid={`bubble-${m.role}`}
            // Bubble trả lời rộng cố định (không co giãn theo từng chữ đang gõ ⇒ không giật).
            className={m.role === 'user' ? userBubble : assistantBubble + ' w-full'}
          >
            {m.role === 'user' ? (
              keepName(m.content)
            ) : (
              <>
                {/* Bubble cuối sinh ra lúc đang stream ⇒ câu trả lời mới ⇒ gõ dần. */}
                <AssistantContent content={m.content} animate={isStreaming && i === messages.length - 1} />
                <VoiceLimitNote id={m.id} text={tc.voiceLimit} />
              </>
            )}
          </div>
        ))
      )}

      {/* "Đang suy nghĩ" chỉ khi chưa có chữ nào — có chữ rồi thì bubble đang gõ là đủ. */}
      {isStreaming && !messages[messages.length - 1]?.content && (
        <div
          data-testid="streaming-indicator"
          className="self-start flex items-center gap-2.5 px-4 py-2.5 rounded-2xl rounded-bl-md
                     bg-white/85 dark:bg-[#2A2320]/85 backdrop-blur-md
                     border border-hong-phan/70 dark:border-white/10
                     text-chu-phu dark:text-kem/80 text-xs mai-bubble-in"
        >
          <div className="flex gap-1">
            <span className="w-1.5 h-1.5 bg-hong-sen rounded-full animate-bounce" style={{ animationDelay: '0ms' }} />
            <span className="w-1.5 h-1.5 bg-vang-non rounded-full animate-bounce" style={{ animationDelay: '150ms' }} />
            <span className="w-1.5 h-1.5 bg-xanh-ngoc rounded-full animate-bounce" style={{ animationDelay: '300ms' }} />
          </div>
          {tc.maiThinking}
        </div>
      )}
    </div>
  );
}
