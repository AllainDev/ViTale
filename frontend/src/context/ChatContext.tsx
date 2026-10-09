'use client';
import { tr } from '../lib/i18n';
import { useLanguage } from './LanguageContext';
import React, { createContext, useContext, useState, useEffect, useCallback, useRef } from 'react';
import { flushSync } from 'react-dom';
import type { ChatMessage, Language } from '@/types/chat';
import {
  listSessions,
  saveSession as persistSession,
  deleteSession as removeSession,
  type StoredSession,
} from '@/components/Chat/chatHistory';
import { API_BASE_URL } from '@/lib/apiBase';
import { clearPendingChat, getPendingChat, savePendingChat } from '@/lib/pendingChat';
import { reportClientError } from '@/lib/clientLog';
import { getQuotaGreeting } from '@/lib/api/quota';
import { track } from '@/lib/analytics';

const API_BASE = API_BASE_URL;
const STORAGE_SESSION = 'vitale_chat_session_id';

/** V3-08: ~40 ký tự/giây theo mặc định; 200+ thì tăng tốc. `prefers-reduced-motion` ⇒ hiện ngay. */
function typingSpeedMs(text: string): number {
  if (typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return 0;
  return text.length >= 200 ? 8 : 30;
}

interface ChatContextValue {
  language: Language;
  setLanguage: (lang: Language) => void;
  gps: { lat: number; lon: number } | null;
  requestGps: () => Promise<void>;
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
  /** V3-08: gọi AI khi `prefillAnswer` rỗng; nếu truyền sẵn, chỉ render mượt (không gọi API). */
  sendMessage: (text: string, prefillAnswer?: string) => Promise<void>;
  clearChat: () => void;
  /** Local list of past sessions (newest first). */
  sessions: StoredSession[];
  refreshSessions: () => void;
  loadSession: (id: string) => boolean;
  removeSessionById: (id: string) => void;
  startNewChat: () => void;
  /** V12: búp bê đang chọn — gửi kèm mỗi tin để tên nhân vật theo búp bê (ActiveDollProvider đặt). */
  setDollProductId: (productId: string | null) => void;
}

const ChatContext = createContext<ChatContextValue>({
  language: 'vi',
  setLanguage: () => {},
  gps: null,
  requestGps: async () => {},
  quota: null,
  refreshQuota: async () => {},
  requestGreeting: async () => {},
  messages: [],
  isStreaming: false,
  isReasoning: false,
  isSpeaking: false,
  sessionId: null,
  sendMessage: async () => {},
  clearChat: () => {},
  sessions: [],
  refreshSessions: () => {},
  loadSession: () => false,
  removeSessionById: () => {},
  startNewChat: () => {},
  setDollProductId: () => {},
});

/** V3-08 + freemium: limit/remaining null với khách (chỉ demo). premium = gói Premium hoặc đã quét QR búp bê. */
export interface ChatQuota {
  mode: 'guest_demo' | 'member_trial' | 'premium';
  limit: number | null;
  remaining: number | null;
  resetAt: string | null;
  used?: number;
  isPremium?: boolean;
  /** true khi hết lượt (remaining = 0) hoặc backend trả 403 CHAT_DAILY_LIMIT_REACHED. */
  locked: boolean;
}

type ServerQuota = Omit<ChatQuota, 'locked'>;

const isLocked = (q: ServerQuota) => q.mode !== 'guest_demo' && q.remaining === 0;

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
    if (!('geolocation' in navigator)) { console.warn('Geolocation not supported'); return; }
    return new Promise<void>((resolve) => {
      navigator.geolocation.getCurrentPosition(
        (pos) => { setGps({ lat: pos.coords.latitude, lon: pos.coords.longitude }); resolve(); },
        (err) => { console.warn('GPS denied', err); resolve(); },
        { enableHighAccuracy: false, timeout: 5000, maximumAge: 60000 },
      );
    });
  }, []);

  const [quota, setQuota] = useState<ChatQuota | null>(() => readServerQuota());

  const refreshQuota = useCallback(async () => {
    try {
      const res = await fetch(`${API_BASE}/chat/quota`, { credentials: 'include' });
      if (!res.ok) { setQuota(null); writeServerQuota(null); return; }
      const data = await res.json() as ServerQuota;
      writeServerQuota(data);
      setQuota({ ...data, locked: isLocked(data) });
    } catch { setQuota(null); writeServerQuota(null); }
  }, []);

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

  const sendMessage = useCallback(async (text: string, prefillAnswer?: string) => {
    if (!text.trim() || isStreaming) return;

    const userMsg: ChatMessage = { id: crypto.randomUUID(), role: 'user', content: text, timestamp: Date.now() };
    const assistantId = crypto.randomUUID();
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
      return;
    }

    let accumulated = '';
    track('chat_message', { mode: quota?.mode ?? 'unknown' });
    try {
      const res = await fetch(`${API_BASE}/chat/stream`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({
          message: text,
          sessionId: sessionId ?? undefined,
          language,
          gpsLat: gps?.lat,
          gpsLon: gps?.lon,
          dollProductId: dollProductIdRef.current ?? undefined,
        }),
      });
      if (!res.ok || !res.body) {
        const body = await res.json().catch(() => null) as { errorCode?: string } | null;
        throw Object.assign(new Error(`HTTP ${res.status}`), { code: body?.errorCode });
      }

      const reader = res.body.getReader();
      const decoder = new TextDecoder();
      let buffer = '';

      while (true) {
        const { done, value } = await reader.read();
        if (done) break;
        buffer += decoder.decode(value, { stream: true });
        let boundary = buffer.indexOf('\n\n');
        while (boundary !== -1) {
          const raw = buffer.substring(0, boundary);
          buffer = buffer.substring(boundary + 2);
          const eventName = (raw.match(/^event:\s*(.+)$/m)?.[1] ?? 'message').trim();
          const dataLine = raw.match(/^data:\s*(.+)$/m)?.[1];
          if (!dataLine) { boundary = buffer.indexOf('\n\n'); continue; }

          let payload: { delta?: string; message?: string; sessionId?: string;
                          action?: string; toolCalls?: string[];
                          content?: string;     // F-046: corrected_content event
                          quota?: { used: number; limit: number; remaining: number; windowResetsAt: string | null } } = {};
          try { payload = JSON.parse(dataLine); } catch { /* malformed line */ }

          if (eventName === 'reasoning') {
            // Model đang suy nghĩ — không tích luỹ, không hiển thị.
          } else if (eventName === 'content') {
            const wasFirstContent = !accumulated;
            if (wasFirstContent) {
              flushSync(() => { setIsReasoning(false); setIsSpeaking(true); });
            } else {
              setIsReasoning(false); setIsSpeaking(true);
            }
            if (payload.delta) accumulated += payload.delta;
            // V3-08: cập nhật nội dung theo đoạn gộp; hiệu ứng "đang gõ" làm ở UI.
            setMessages((prev) => prev.map((m) => m.id === assistantId ? { ...m, content: accumulated } : m));
          } else if (eventName === 'done') {
            setIsReasoning(false); setIsSpeaking(false);
            setMessages((prev) => prev.map((m) => m.id === assistantId
              ? { ...m, tags: payload.action ? payload.action.split(',') : [], toolCalls: payload.toolCalls } : m));
            if (!sessionId && payload.sessionId) { setSessionId(payload.sessionId); localStorage.setItem(STORAGE_SESSION, payload.sessionId); }
          } else if (eventName === 'corrected_content') {
            // F-046: bản đã tách từ (segmenter) thay cho chữ stream thô; gửi trước `done`.
            if (typeof payload.content === 'string' && payload.content.length > 0) {
              accumulated = payload.content;
              setMessages((prev) => prev.map((m) => m.id === assistantId ? { ...m, content: accumulated } : m));
            }
          } else if (eventName === 'error') {
            throw new Error(payload.message ?? 'Stream error');
          }
          boundary = buffer.indexOf('\n\n');
        }
      }
      await animateAssistantText(assistantId, accumulated);
    } catch (err) {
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
      console.warn('[ChatContext] sendMessage error:', err);
      if (code === 'CHAT_LOGIN_REQUIRED') {
        savePendingChat(text);
      } else if (code === 'CHAT_DAILY_LIMIT_REACHED') {
        setQuota((prev) => prev ? { ...prev, locked: true, remaining: 0 } : prev);
        void refreshQuota();
      } else if (code && code in errorsT) {
        void refreshQuota();
      } else {
        reportClientError({ message: `chat_stream_error ${code ?? 'unknown'}` });
      }
    } finally {
      setIsStreaming(false); setIsReasoning(false); setIsSpeaking(false);
    }
  }, [language, gps, sessionId, isStreaming, refreshQuota, animateAssistantText, quota?.mode]);

  const requestGreeting = useCallback(async () => {
    try {
      const { message } = await getQuotaGreeting();
      setMessages((prev) => [...prev, { id: crypto.randomUUID(), role: 'assistant' as const, content: message, timestamp: Date.now() }]);
    } catch (err) {
      console.warn('[ChatContext] greeting error:', err);
    }
  }, []);

  // Sau khi các hằng được khai báo xong, sendMessage đã đóng ⇒ useEffect gọi lại sendMessage OK.
  const sendMessageRef = useRef(sendMessage);
  useEffect(() => { sendMessageRef.current = sendMessage; }, [sendMessage]);

  // (tách ra để accumulated nằm trong scope; tránh khai báo sau khi dùng)

  const clearChat = useCallback(() => {
    setMessages([]); setSessionId(null); localStorage.removeItem(STORAGE_SESSION);
  }, []);

  const loadSession = useCallback((id: string): boolean => {
    const stored = listSessions().find((s) => s.id === id);
    if (!stored) return false;
    setMessages(stored.messages); setSessionId(stored.id); localStorage.setItem(STORAGE_SESSION, id);
    return true;
  }, []);

  const removeSessionById = useCallback((id: string) => { removeSession(id); refreshSessions(); }, [refreshSessions]);
  const startNewChat = useCallback(() => { setMessages([]); setSessionId(null); localStorage.removeItem(STORAGE_SESSION); }, []);

  /** V3-08: sau đăng nhập, gửi 1 lần câu hỏi đã lưu (nếu có), rồi xoá. */
  useEffect(() => {
    if (quota?.mode !== 'premium' && quota?.mode !== 'member_trial') return;
    const pending = getPendingChat();
    if (!pending) return;
    clearPendingChat();
    sendMessageRef.current(pending);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- chỉ chạy khi mode vừa chuyển sang đã đăng nhập
  }, [quota?.mode]);

  return (
    <ChatContext.Provider value={{
      language, setLanguage, gps, requestGps,
      messages, isStreaming, isReasoning, isSpeaking, sessionId, sendMessage, clearChat,
      sessions, refreshSessions, loadSession, removeSessionById, startNewChat, setDollProductId,
      quota, refreshQuota, requestGreeting,
    }}>
      {children}
    </ChatContext.Provider>
  );
}

export const useChat = () => useContext(ChatContext);