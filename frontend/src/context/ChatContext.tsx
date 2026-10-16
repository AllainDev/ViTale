'use client';
import { tr } from '../lib/i18n';
import { useLanguage } from './LanguageContext';
import { useAuth } from './AuthContext';
import React, { createContext, useContext, useState, useEffect, useCallback, useRef } from 'react';
import { flushSync } from 'react-dom';
import type { ChatMessage, Language } from '@/types/chat';
import { getAccessoryPrompt, getAccessoryDisplay, type AccessoryKey } from '../lib/accessoryStories';
import {
  listSessions,
  saveSession as persistSession,
  deleteSession as removeSession,
  type StoredSession,
} from '@/components/Chat/chatHistory';
import { API_BASE_URL } from '@/lib/apiBase';
import { clearPendingChat, getPendingChat, savePendingChat, subscribePendingChat } from '@/lib/pendingChat';
import { reportClientError } from '@/lib/clientLog';
import { getQuotaGreeting } from '@/lib/api/quota';
import { track } from '@/lib/analytics';
import { feedSpeech } from '@/lib/tts';

const API_BASE = API_BASE_URL;
const STORAGE_SESSION = 'vitale_chat_session_id';
/** V-32.9b: key lưu timestamp user dismiss accessory hint dot. Auto-expire sau 30 ngày. */
const STORAGE_HINT_DISMISSED = 'vitale.accessoryHint.dismissedAt';
/** V-32.9b: hint dot chỉ ẩn nếu dismiss < 30 ngày trước. Quá 30 ngày → show lại cho user
 * (tránh trường hợp user quên tính năng nhưng bị khóa vĩnh viễn). */
const HINT_DISMISS_TTL_MS = 30 * 24 * 60 * 60 * 1000;

/** V3-08: ~40 ký tự/giây theo mặc định; 200+ thì tăng tốc. `prefers-reduced-motion` ⇒ hiện ngay. */
function typingSpeedMs(text: string): number {
  if (typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return 0;
  return text.length >= 200 ? 8 : 30;
}

interface ChatContextValue {
  language: Language;
  setLanguage: (lang: Language) => void;
  gps: { lat: number; lon: number } | null;
  requestGps: () => Promise<{ lat: number; lon: number } | null>;
  /** V3-08: quota theo tài khoản (giờ VN). null = chưa load. */
  quota: ChatQuota | null;
  refreshQuota: () => Promise<void>;
  /** Hết lượt: xin lời chào upsell (không tốn lượt, không lưu server) — hiện như bong bóng trợ lý. */
  requestGreeting: () => Promise<void>;
  messages: ChatMessage[];
  /** True từ khi gọi sendMessage cho tới khi stream kết thúc (success/error). */
  isStreaming: boolean;
  /** True trong khi model đang suy nghĩ (chỉ nhận reasoning events, chưa có content). */
  isReasoning: boolean;
  /** True khi model bắt đầu gửi content (deltas). Avatar nên 'talking'. */
  isSpeaking: boolean;
  sessionId: string | null;
  /** V3-08: gọi AI khi `prefillAnswer` rỗng; nếu truyền sẵn, chỉ render mượt (không gọi API).
   *  V-32.9d: `displayText` = nhãn ngắn hiện trong chat thay cho prompt dài.
   *  V4-05: true = server đã nhận câu (có chữ trả lời / trả lời xong / nhánh demo); false = dừng sớm (bận, lỗi HTTP, mất mạng). */
  sendMessage: (text: string, prefillAnswer?: string, displayText?: string) => Promise<boolean>;
  /** V4-05: câu khách gõ khi chưa đăng nhập (localStorage 24 giờ) — hiện thẻ "Hỏi Nàng Tấm", không tự gửi. */
  pendingQuestion: string | null;
  askPendingQuestion: () => Promise<void>;
  dismissPendingQuestion: () => void;
  clearChat: () => void;
  /** Local list of past sessions (newest first). */
  sessions: StoredSession[];
  refreshSessions: () => void;
  loadSession: (id: string) => boolean;
  removeSessionById: (id: string) => void;
  startNewChat: () => void;
  /** V12: búp bê đang chọn — gửi kèm mỗi tin để tên nhân vật theo búp bê (ActiveDollProvider đặt). */
  setDollProductId: (productId: string | null) => void;
  /** V-32.9: Auto-prompt khi user chạm vào hot-zone phụ kiện trên 3D model. */
  askAboutAccessory: (key: AccessoryKey) => Promise<void>;
  /** V-32.9b: đánh dấu user đã "khám phá" tính năng — ẩn hint dot và lưu localStorage 30 ngày. */
  dismissAccessoryHint: () => void;
  /** V-32.9b: mirror của persisted dismissed state — CompanionPanel pass xuống AccessoryHotZones. */
  accessoryHintDismissed: boolean;
}

const ChatContext = createContext<ChatContextValue>({
  language: 'vi',
  setLanguage: () => {},
  gps: null,
  requestGps: async () => null,
  quota: null,
  refreshQuota: async () => {},
  requestGreeting: async () => {},
  messages: [],
  isStreaming: false,
  isReasoning: false,
  isSpeaking: false,
  sessionId: null,
  sendMessage: async () => false,
  pendingQuestion: null,
  askPendingQuestion: async () => {},
  dismissPendingQuestion: () => {},
  clearChat: () => {},
  sessions: [],
  refreshSessions: () => {},
  loadSession: () => false,
  removeSessionById: () => {},
  startNewChat: () => {},
  setDollProductId: () => {},
  askAboutAccessory: async () => {},
  dismissAccessoryHint: () => {},
  accessoryHintDismissed: false,
});

/** V3-08 + freemium: khách chưa đăng nhập không hỏi AI thật (guest_demo, chỉ chip demo). premium = gói Premium hoặc đã quét QR búp bê. */
export interface ChatQuota {
  mode: 'guest_demo' | 'member_trial' | 'premium';
  limit: number | null;
  remaining: number | null;
  resetAt: string | null;
  used?: number;
  isPremium?: boolean;
  /** Số câu/ngày khi có búp bê / Premium (CHAT_PREMIUM_DAILY_LIMIT) — màn hết lượt hiện số này (FINDINGS V4-004). */
  premiumLimit?: number;
  /** true khi hết lượt (remaining = 0) hoặc backend trả 403 CHAT_DAILY_LIMIT_REACHED. */
  locked: boolean;
}

type ServerQuota = Omit<ChatQuota, 'locked'>;

const isLocked = (q: ServerQuota) => q.remaining === 0;

/** "gần đây", "near me"… (bỏ dấu, khớp QueryIntent.IsNearMe ở backend). */
export function asksNearMe(text: string): boolean {
  const folded = text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().replace(/đ/g, 'd');
  return /\b(gan day|quanh day|gan toi|gan minh|near me|nearby|around here|close by|near here|closest|nearest)\b/.test(folded);
}

function readServerQuota(): ChatQuota | null {
  try {
    const raw = sessionStorage.getItem('vitale:serverQuota');
    if (!raw) return null;
    const parsed = JSON.parse(raw) as ServerQuota;
    return { ...parsed, locked: isLocked(parsed) };
  } catch { return null; }
}

function writeServerQuota(q: ServerQuota | null) {
  try {
    if (q) sessionStorage.setItem('vitale:serverQuota', JSON.stringify(q));
    else sessionStorage.removeItem('vitale:serverQuota');
  } catch { /* private mode */ }
}

export function ChatProvider({ children }: { children: React.ReactNode }) {
  const { language, setLanguage: setSiteLanguage } = useLanguage();
  const [gps, setGps] = useState<{ lat: number; lon: number } | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [isStreaming, setIsStreaming] = useState(false);
  // Khoá đồng bộ: 2 lần chạm nhanh (chấm vàng / nút gửi) xảy ra trước khi state isStreaming kịp cập nhật ⇒ chặn lần thứ 2.
  const busyRef = useRef(false);
  const [isReasoning, setIsReasoning] = useState(false);
  const [isSpeaking, setIsSpeaking] = useState(false);
  const [sessions, setSessions] = useState<StoredSession[]>([]);
  const dollProductIdRef = useRef<string | null>(null);
  const setDollProductId = useCallback((productId: string | null) => { dollProductIdRef.current = productId; }, []);

  const refreshSessions = useCallback(() => { setSessions(listSessions()); }, []);

  const hydrateSession = useCallback(async (sid: string) => {
    try {
      const res = await fetch(`${API_BASE}/chat/sessions/${sid}/messages`, { credentials: 'include' });
      if (!res.ok) return;
      const data = await res.json();
      const loaded: ChatMessage[] = (data.messages || []).map((m: { id: string; role: ChatMessage['role']; content: string; createdAt: string }) => ({
        id: m.id,
        role: m.role,
        content: m.content,
        timestamp: new Date(m.createdAt).getTime(),
      }));
      setMessages(loaded);
    } catch (err) {
      console.warn('Failed to hydrate session', err);
    }
  }, []);

  useEffect(() => {
    const savedSession = localStorage.getItem(STORAGE_SESSION);
    if (savedSession) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- khôi phục phiên từ localStorage sau khi mount (tránh lệch hydration SSR)
      setSessionId(savedSession);
      hydrateSession(savedSession);
    }
    refreshSessions();
  }, [refreshSessions, hydrateSession]);

  // V-32.9b: hydrated accessoryHintDismissed từ localStorage — check TTL 30 ngày.
  // Mount-time chỉ chạy một lần; dismiss/clear là explicit qua dismissAccessoryHint.
  const [accessoryHintDismissed, setAccessoryHintDismissed] = useState<boolean>(false);
  useEffect(() => {
    const raw = localStorage.getItem(STORAGE_HINT_DISMISSED);
    if (!raw) return;
    const ts = Number(raw);
    if (!Number.isFinite(ts)) {
      // Garbage value → xoá, hiển thị lại.
      localStorage.removeItem(STORAGE_HINT_DISMISSED);
      return;
    }
    if (Date.now() - ts >= HINT_DISMISS_TTL_MS) {
      // Quá 30 ngày → expire, hiển thị lại hint.
      localStorage.removeItem(STORAGE_HINT_DISMISSED);
      return;
    }
    // Còn hạn → suppress.
    // eslint-disable-next-line react-hooks/set-state-in-effect -- đọc flag từ localStorage (browser-only) sau khi mount để tránh lệch hydration SSR
    setAccessoryHintDismissed(true);
  }, []);

  // Auto-save current session to local history whenever messages change
  useEffect(() => {
    if (!sessionId || messages.length === 0) return;
    persistSession(sessionId, messages);
    // eslint-disable-next-line react-hooks/set-state-in-effect -- đồng bộ với localStorage — đọc dữ liệu chỉ có ở trình duyệt sau khi mount; đưa vào render sẽ lệch hydration SSR
    refreshSessions();
  }, [messages, sessionId, refreshSessions]);

  const setLanguage = useCallback((lang: Language) => {
    setSiteLanguage(lang);
    setSessionId(null);
    localStorage.removeItem(STORAGE_SESSION);
  }, [setSiteLanguage]);

  const requestGps = useCallback(async () => {
    if (!('geolocation' in navigator)) { console.warn('Geolocation not supported'); return null; }
    return new Promise<{ lat: number; lon: number } | null>((resolve) => {
      navigator.geolocation.getCurrentPosition(
        (pos) => {
          const p = { lat: pos.coords.latitude, lon: pos.coords.longitude };
          setGps(p); resolve(p);
        },
        (err) => { console.warn('GPS denied', err); resolve(null); },
        { enableHighAccuracy: false, timeout: 5000, maximumAge: 60000 },
      );
    });
  }, []);

  // Không đọc sessionStorage lúc khởi tạo: HTML dựng sẵn không có quota ⇒ lệch hydration
  // (chip gợi ý hiện ở client mà không có ở server). Đọc bản lưu tạm sau khi mount.
  const [quota, setQuota] = useState<ChatQuota | null>(null);
  // Câu trả lời đang được đọc to (mỗi câu trả lời chỉ đọc 1 lần, lúc vừa sinh ra).
  const liveReplyRef = useRef<string | null>(null);
  useEffect(() => {
    const id = liveReplyRef.current;
    if (!id) return;
    const m = messages.find((x) => x.id === id);
    if (m?.role === 'assistant' && m.content) feedSpeech(id, m.content, !isStreaming, m.language ?? language);
    if (!isStreaming) liveReplyRef.current = null;
  }, [messages, isStreaming, language]);
  const refreshQuota = useCallback(async () => {
    try {
      const res = await fetch(`${API_BASE}/chat/quota`, { credentials: 'include' });
      if (!res.ok) { setQuota(null); writeServerQuota(null); return; }
      const data = await res.json() as ServerQuota;
      writeServerQuota(data);
      setQuota({ ...data, locked: isLocked(data) });
    } catch { setQuota(null); writeServerQuota(null); }
  }, []);

  // Cache sessionStorage cho hiện ngay sau hydration, rồi luôn lấy số mới (cache có thể đã cũ / khác cấu trúc).
  // Đăng nhập / đăng xuất trong SPA (router.push, không tải lại trang) ⇒ lấy lại quota ⇒ thẻ câu chờ hiện/ẩn theo mode.
  const { isAuthenticated } = useAuth();
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- sessionStorage chỉ có ở trình duyệt, đọc sau hydration
    setQuota((q) => q ?? readServerQuota());
    void refreshQuota();
  }, [refreshQuota, isAuthenticated]);

  /** V3-08: hiện chữ mượt bằng rAF (chunk ~40 ký tự/giây; dồn cục thì tăng tốc). */
  const animateAssistantText = useCallback(async (assistantId: string, fullText: string) => {
    const speed = typingSpeedMs(fullText);
    if (speed === 0) {
      setMessages((prev) => prev.map((m) => m.id === assistantId ? { ...m, content: fullText } : m));
      return;
    }
    let shown = '';
    let i = 0;
    const total = fullText.length;
    while (i < total) {
      // Lấy đến ký tự không phải khoảng trắng tiếp theo (giữ tốc độ cảm nhận)
      const end = Math.min(i + 3, total);
      shown = fullText.slice(0, end);
      i = end;
      setMessages((prev) => prev.map((m) => m.id === assistantId ? { ...m, content: shown } : m));
      await new Promise<void>((r) => setTimeout(r, speed));
    }
  }, []);

  /**
   * V-32.9f — Shared SSE consumer. Used by both /chat/stream (LLM) and
   * /chat/accessory/{key} (KB-direct quick answer). Same SSE event schema
   * (`event: content\ndata: {delta:"x"}\n\n` + `event: done`) on both endpoints.
   */
  const consumeSseStream = useCallback(async (
    reader: ReadableStreamDefaultReader<Uint8Array>,
    assistantId: string,
    onFirstContent?: () => void,
  ): Promise<{ accumulated: string; tags: string[]; toolCalls: string[]; source: string | null }> => {
    const decoder = new TextDecoder();
    let buffer = '';
    let accumulated = '';
    let tags: string[] = [];
    let toolCalls: string[] = [];
    let source: string | null = null;

    try {
      while (true) {
        const { done, value } = await reader.read();
        if (done) break;
        buffer += decoder.decode(value, { stream: true });

        // Tách SSE events (kết thúc bằng \n\n)
        let boundary = buffer.indexOf('\n\n');
        while (boundary !== -1) {
          const raw = buffer.substring(0, boundary);
          buffer = buffer.substring(boundary + 2);

          const eventName = (raw.match(/^event:\s*(.+)$/m)?.[1] ?? 'message').trim();
          const dataLine = raw.match(/^data:\s*(.+)$/m)?.[1];
          if (!dataLine) {
            boundary = buffer.indexOf('\n\n');
            continue;
          }

          let payload: { delta?: string; message?: string; sessionId?: string;
                          language?: string;    // meta: ngôn ngữ câu trả lời
                          action?: string; toolCalls?: string[];
                          content?: string;     // F-046: corrected_content event
                          source?: string;     // V-32.9f: KB row source for quick answer
                          quickAnswer?: boolean; // V-32.9f: phân biệt KB vs LLM
                          startIndex?: number; removeLen?: number; newText?: string; // V-32.32: content_replace
                          quota?: { used: number; limit: number; remaining: number; windowResetsAt: string | null } } = {};
          try { payload = JSON.parse(dataLine); } catch { /* malformed line */ }

          if (eventName === 'meta') {
            // Hỏi tiếng Anh trên trang tiếng Việt (hay ngược lại) ⇒ đọc TTS theo ngôn ngữ câu trả lời.
            const lang = payload.language;
            if (lang === 'vi' || lang === 'en') {
              setMessages((prev) => prev.map((m) => (m.id === assistantId ? { ...m, language: lang } : m)));
            }
          } else if (eventName === 'reasoning') {
            // Model đang suy nghĩ — không tích luỹ, không hiển thị trong chat.
            // Avatar vẫn 'idle' (chỉ hiện "đang nghĩ..." label).
          } else if (eventName === 'content') {
            // React 18 batch tất cả setState trong async callback (SSE loop) →
            // isSpeaking không commit cho đến khi stream kết thúc, nên avatar
            // KHÔNG chuyển sang 'talking' trong lúc đang trả lời. flushSync ép
            // React render ngay từng event content đầu tiên.
            const wasFirstContent = !accumulated;
            if (wasFirstContent) {
              onFirstContent?.();
              flushSync(() => {
                setIsReasoning(false);
                setIsSpeaking(true);
              });
            } else {
              setIsReasoning(false);
              setIsSpeaking(true);
            }
            if (payload.delta) accumulated += payload.delta;
            setMessages((prev) => prev.map((m) =>
              m.id === assistantId ? { ...m, content: accumulated } : m,
            ));
          } else if (eventName === 'content_replace') {
            // V-32.32: in-place replacement for post-processor rewrites (e.g. '# # #'
            // collapsed to '###', ALL-CAPS body softened, CamelCase word boundary
            // inserted). Backend computed common-prefix length commonLen; it sends
            // {startIndex, removeLen, newText} meaning: replace
            // accumulated[startIndex..startIndex+removeLen] with newText. Frontend
            // splices in place so user sees corrected text immediately instead of
            // waiting for the final corrected_content event.
            const startIndex = typeof payload.startIndex === 'number' ? payload.startIndex : 0;
            const removeLen = typeof payload.removeLen === 'number' ? payload.removeLen : 0;
            const newText = typeof payload.newText === 'string' ? payload.newText : '';
            const safeStart = Math.max(0, Math.min(startIndex, accumulated.length));
            const safeEnd = Math.max(safeStart, Math.min(startIndex + removeLen, accumulated.length));
            accumulated = accumulated.substring(0, safeStart) + newText + accumulated.substring(safeEnd);
            setMessages((prev) => prev.map((m) =>
              m.id === assistantId ? { ...m, content: accumulated } : m,
            ));
          } else if (eventName === 'done') {
            setIsReasoning(false);
            setIsSpeaking(false);
            if (payload.action) tags = payload.action.split(',');
            if (payload.toolCalls) toolCalls = payload.toolCalls;
            if (payload.source) source = payload.source;
            setMessages((prev) => prev.map((m) =>
              m.id === assistantId
                ? {
                    ...m,
                    tags,
                    toolCalls,
                    // Tag chip for quick-answer (V-32.9f): show source provenance
                    // so user knows this came from KB not LLM (no hallucination risk).
                  }
                : m,
            ));
            if (!sessionId && payload.sessionId) {
              setSessionId(payload.sessionId);
              localStorage.setItem(STORAGE_SESSION, payload.sessionId);
            }
          } else if (eventName === 'corrected_content') {
            // Replace streaming bubble with the server's final post-processed text.
            // Sent AFTER all `content` deltas (just before `done`), only when it differs.
            const corrected = payload.content;
            if (typeof corrected === 'string' && corrected.length > 0) {
              setMessages((prev) => prev.map((m) =>
                m.id === assistantId ? { ...m, content: corrected } : m,
              ));
              accumulated = corrected;
            }
          } else if (eventName === 'error') {
            throw new Error(payload.message ?? 'Stream error');
          }

          boundary = buffer.indexOf('\n\n');
        }
      }
    } catch (streamErr) {
      // Signal up to caller: stream consumer bị lỗi giữa chừng.
      throw streamErr;
    }

    return { accumulated, tags, toolCalls, source };
  }, [sessionId]);


  // V4-05: câu chờ — đọc lại khi mount, khi đăng nhập/đăng xuất (quota.mode đổi), khi tab khác đổi.
  const [pendingQuestion, setPendingQuestion] = useState<string | null>(null);
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- localStorage chỉ có ở trình duyệt, đọc sau hydration
    setPendingQuestion(getPendingChat());
  }, [quota?.mode]);
  useEffect(() => subscribePendingChat(() => setPendingQuestion(getPendingChat())), []);

  /**
   * Lỗi chat (/chat/stream hoặc chạm mũ/áo): đổi bubble trống thành thông báo; hết lượt ⇒ khoá. Chưa đăng nhập ⇒ lưu câu hỏi
   * làm câu chờ (thẻ "Hỏi Nàng Tấm" sau đăng nhập; pendingText null ⇒ không lưu, vd. chạm mũ/áo).
   */
  const showChatError = useCallback((err: unknown, assistantId: string, pendingText: string | null) => {
    setIsReasoning(false); setIsSpeaking(false);
    const code = err && typeof err === 'object' && 'code' in err ? (err as { code?: string }).code : undefined;
    const errorsT = tr(language).quota.errors;
    const notice = (code && errorsT[code as keyof typeof errorsT]) || tr(language).chat.connectionLost;
    setMessages((prev) => {
      const assistant = prev.find((m) => m.id === assistantId);
      if (assistant && assistant.content === '') {
        return prev.map((m) => m.id === assistantId
          ? { ...m, role: 'system' as const, content: notice } : m);
      }
      return [...prev, { id: crypto.randomUUID(), role: 'system' as const, content: notice, timestamp: Date.now() }];
    });
    console.warn('[ChatContext] chat error:', err);
    if (code === 'CHAT_LOGIN_REQUIRED') {
      // Đăng nhập xong câu hỏi này hiện thành thẻ "Hỏi Nàng Tấm" (V4-05).
      if (pendingText) { savePendingChat(pendingText); setPendingQuestion(pendingText); }
    } else if (code === 'CHAT_DAILY_LIMIT_REACHED') {
      setQuota((prev) => prev ? { ...prev, locked: true, remaining: 0 } : prev);
      void refreshQuota();
    } else if (code && code in errorsT) {
      void refreshQuota();
    } else {
      reportClientError({ message: `chat_stream_error ${code ?? 'unknown'}` });
    }
  }, [language, refreshQuota]);

  const sendMessage = useCallback(async (text: string, prefillAnswer?: string, displayText?: string): Promise<boolean> => {
    if (!text.trim() || isStreaming || busyRef.current) return false;
    busyRef.current = true;

    // V-32.9d: `displayText` (optional) cho phép caller (askAboutAccessory) gửi
    // retrieval prompt đầy đủ cho LLM nhưng chat chỉ hiện short label "Áo dài"
    // — tránh prompt dài nhiều chữ hiện trong lịch sử chat gây noise.
    const visible = (displayText ?? text).trim() || text;

    const userMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: visible,
      timestamp: Date.now(),
    };
    const assistantId = crypto.randomUUID();
    liveReplyRef.current = assistantId;
    setMessages((prev) => [...prev, userMsg, { id: assistantId, role: 'assistant', content: '', timestamp: Date.now() }]);
    setIsStreaming(true);
    setIsReasoning(true);
    setIsSpeaking(false);

    // V3-08: nhánh demo — render trả lời soạn sẵn, KHÔNG gọi API.
    if (prefillAnswer) {
      await new Promise<void>((r) => setTimeout(r, 800));
      setIsReasoning(false); setIsSpeaking(true);
      await animateAssistantText(assistantId, prefillAnswer);
      setIsStreaming(false); setIsReasoning(false); setIsSpeaking(false);
      busyRef.current = false;
      return true;
    }

    track('chat_message', { mode: quota?.mode ?? 'unknown' });
    // Hỏi "gần đây" mà chưa có vị trí ⇒ xin GPS ngay; khách từ chối thì Nàng Tấm hỏi khách đang ở đâu.
    const pos = gps ?? (asksNearMe(text) ? await requestGps() : null);
    let received = false;
    try {
      const res = await fetch(`${API_BASE}/chat/stream`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({
          message: text,
          sessionId: sessionId ?? undefined,
          language,
          gpsLat: pos?.lat,
          gpsLon: pos?.lon,
          dollProductId: dollProductIdRef.current ?? undefined,
        }),
      });
      if (!res.ok || !res.body) {
        const body = await res.json().catch(() => null) as { errorCode?: string } | null;
        throw Object.assign(new Error(`HTTP ${res.status}`), { code: body?.errorCode });
      }

      await consumeSseStream(res.body.getReader(), assistantId, () => { received = true; });
      received = true;
      void refreshQuota(); // số câu còn lại trên banner
    } catch (err) {
      showChatError(err, assistantId, text);
    } finally {
      setIsStreaming(false); setIsReasoning(false); setIsSpeaking(false);
      busyRef.current = false;
    }
    return received;
  }, [language, gps, requestGps, sessionId, isStreaming, animateAssistantText, quota?.mode, consumeSseStream, showChatError]);

  const requestGreeting = useCallback(async () => {
    try {
      const { message } = await getQuotaGreeting();
      setMessages((prev) => [...prev, { id: crypto.randomUUID(), role: 'assistant' as const, content: message, timestamp: Date.now() }]);
    } catch (err) {
      console.warn('[ChatContext] greeting error:', err);
    }
  }, []);

  /** V4-05: bấm "Hỏi Nàng Tấm" (có thao tác ⇒ trình duyệt cho phát giọng). Gửi lỗi ⇒ giữ lại câu chờ. */
  const askPendingQuestion = useCallback(async () => {
    const text = getPendingChat();
    clearPendingChat();
    setPendingQuestion(null);
    if (!text) return;
    if (!(await sendMessage(text))) {
      savePendingChat(text);
      setPendingQuestion(text);
    }
  }, [sendMessage]);

  const dismissPendingQuestion = useCallback(() => {
    clearPendingChat();
    setPendingQuestion(null);
  }, []);

  /**
   * V-32.9f — Send accessory quick answer (KB-direct, bypass LLM).
   *
   * Click nón ba tầm / áo tứ thân → fetch `/chat/accessory/{key}` → SSE stream
   * đọc thẳng KB row (~80-150 chars), emit char-by-char với 30ms cadence.
   * Kết quả: sub-second response (vs 17s LLM round-trip) + typewriter UX.
   *
   * Nếu backend trả 404 (KB row missing, vd race-condition với SQL insert): fallback
   * về sendMessage(prompt, label) để vẫn có LLM answer (chậm hơn nhưng không break UX).
   */
  const sendQuickAccessory = useCallback(async (key: AccessoryKey, label: string) => {
    if (isStreaming || busyRef.current) return;
    busyRef.current = true;

    const userMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: label,
      timestamp: Date.now(),
    };
    const assistantId = crypto.randomUUID();
    liveReplyRef.current = assistantId;
    setMessages((prev) => [
      ...prev,
      userMsg,
      { id: assistantId, role: 'assistant', content: '', timestamp: Date.now() },
    ]);
    setIsStreaming(true);
    setIsReasoning(true);
    setIsSpeaking(false);

    let quickAnswerOk = false;
    try {
      const res = await fetch(
        `${API_BASE}/chat/accessory/${encodeURIComponent(key)}?language=${encodeURIComponent(language)}`,
        {
          method: 'GET',
          credentials: 'include',
        },
      );

      if (res.status === 404) {
        // KB row missing — fallback to LLM path.
        const fallbackPrompt = getAccessoryPrompt(key, language);
        // Inline fallback: chat already has user+assistant bubbles; just trigger
        // streaming via dedicated LLM call. Will use up quota like regular message.
        setIsStreaming(false);
        setIsReasoning(false);
        // Bỏ cả câu hỏi lẫn bubble trống — sendMessage tự thêm lại câu hỏi (trước đây chỉ bỏ bubble ⇒ câu hỏi hiện 2 lần).
        setMessages((prev) => prev.filter((m) => m.id !== assistantId && m.id !== userMsg.id));
        busyRef.current = false;
        await sendMessage(fallbackPrompt, undefined, label);
        return;
      }
      if (!res.ok || !res.body) {
        // Hết lượt / chưa xác minh email… ⇒ báo như câu gõ tay, KHÔNG rơi xuống nhánh hỏi AI bên dưới.
        const body = await res.json().catch(() => null) as { errorCode?: string } | null;
        if (body?.errorCode && body.errorCode in tr(language).quota.errors) {
          showChatError(Object.assign(new Error(`HTTP ${res.status}`), { code: body.errorCode }), assistantId, null);
          setIsStreaming(false);
          busyRef.current = false;
          return;
        }
        throw new Error(`HTTP ${res.status}`);
      }

      await consumeSseStream(res.body.getReader(), assistantId);
      quickAnswerOk = true;
    } catch (err) {
      console.warn(`[ChatContext] quick accessory ${key} failed; attempting fallback`, err);
      // Nếu quick path fail (network, parser, etc.) → fallback to LLM.
      setIsStreaming(false);
      setIsReasoning(false);
      try {
        setMessages((prev) => prev.filter((m) => m.id !== assistantId && m.id !== userMsg.id));
        busyRef.current = false;
        const fallbackPrompt = getAccessoryPrompt(key, language);
        await sendMessage(fallbackPrompt, undefined, label);
        return;
      } catch (fallbackErr) {
        console.warn('[ChatContext] accessory LLM fallback also failed:', fallbackErr);
      }
    } finally {
      if (quickAnswerOk) {
        setIsStreaming(false);
        setIsReasoning(false);
        setIsSpeaking(false);
        busyRef.current = false;
      }
    }
  }, [isStreaming, language, consumeSseStream, sendMessage, showChatError]);

  const clearChat = useCallback(() => {
    setMessages([]); setSessionId(null); localStorage.removeItem(STORAGE_SESSION);
  }, []);

  const loadSession = useCallback((id: string): boolean => {
    const stored = listSessions().find((s) => s.id === id);
    if (!stored) return false;
    setMessages(stored.messages); setSessionId(stored.id); localStorage.setItem(STORAGE_SESSION, id);
    return true;
  }, []);

  const removeSessionById = useCallback((id: string) => {
    removeSession(id);
    refreshSessions();
    // Xoá cả bản trên server (404 = phiên chưa từng lưu / không phải của mình ⇒ bỏ qua).
    void fetch(`${API_BASE}/chat/sessions/${encodeURIComponent(id)}`, { method: 'DELETE', credentials: 'include' }).catch(() => {});
    // Xoá đúng cuộc đang mở ⇒ về khung chat trống, nếu không auto-save sẽ ghi nó lại.
    if (id === sessionId) { setMessages([]); setSessionId(null); localStorage.removeItem(STORAGE_SESSION); }
  }, [refreshSessions, sessionId]);
  const startNewChat = useCallback(() => { setMessages([]); setSessionId(null); localStorage.removeItem(STORAGE_SESSION); }, []);

  /** V-32.9b: ghi timestamp dismiss + set state → hint dot ẩn ngay. Persist 30 ngày. */
  const dismissAccessoryHint = useCallback(() => {
    const ts = Date.now();
    localStorage.setItem(STORAGE_HINT_DISMISSED, String(ts));
    setAccessoryHintDismissed(true);
  }, []);

  // V-32.9: Auto-ask câu hỏi theo hot-zone accessory được chạm.
  // V-32.9d: gửi retrieval prompt đầy đủ cho LLM, NHƯNG chat chỉ hiện
  //   display name "Áo dài" / "Nón ba tầm" thay vì prompt dài.
  // Vì askAboutAccessory gọi sendMessage (đã có isStreaming + quota guard),
  // không cần guard lặp lại.
  // V-32.9b: tap-zone = user đã "khám phá" tính năng → tự động dismiss hint dot.
  // V-32.9f: route accessory taps qua sendQuickAccessory (KB-direct, sub-second).
  // Fallback về sendMessage nếu backend trả 404 hoặc stream fail.
  const askAboutAccessory = useCallback(async (key: AccessoryKey) => {
    dismissAccessoryHint();
    const label = getAccessoryDisplay(key, language);
    await sendQuickAccessory(key, label);
  // sendQuickAccessory captured đã ổn định (useCallback ref), language lấy từ closure.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [sendQuickAccessory, language, dismissAccessoryHint]);

  return (
    <ChatContext.Provider value={{
      language, setLanguage, gps, requestGps,
      messages, isStreaming, isReasoning, isSpeaking, sessionId, sendMessage, clearChat,
      pendingQuestion, askPendingQuestion, dismissPendingQuestion,
      sessions, refreshSessions, loadSession, removeSessionById, startNewChat, setDollProductId,
      askAboutAccessory, dismissAccessoryHint, accessoryHintDismissed,
      quota, refreshQuota, requestGreeting,
    }}>
      {children}
    </ChatContext.Provider>
  );
}

export const useChat = () => useContext(ChatContext);