'use client';
import { tr } from '../lib/i18n';
import { useLanguage } from './LanguageContext';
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

const API_BASE = API_BASE_URL;
const STORAGE_SESSION = 'vitale_chat_session_id';
/** V-32.9b: key lưu timestamp user dismiss accessory hint dot. Auto-expire sau 30 ngày. */
const STORAGE_HINT_DISMISSED = 'vitale.accessoryHint.dismissedAt';
/** V-32.9b: hint dot chỉ ẩn nếu dismiss < 30 ngày trước. Quá 30 ngày → show lại cho user
 * (tránh trường hợp user quên tính năng nhưng bị khóa vĩnh viễn). */
const HINT_DISMISS_TTL_MS = 30 * 24 * 60 * 60 * 1000;

interface ChatContextValue {
  language: Language;
  setLanguage: (lang: Language) => void;
  gps: { lat: number; lon: number } | null;
  requestGps: () => Promise<void>;
  /** V26: quota chat của khách (theo IP). null = chưa load. */
  quota: ChatQuota | null;
  refreshQuota: () => Promise<void>;
  messages: ChatMessage[];
  /** True từ khi gọi sendMessage cho tới khi stream kết thúc (success/error). */
  isStreaming: boolean;
  /** True trong khi model đang suy nghĩ (chỉ nhận reasoning events, chưa có content). */
  isReasoning: boolean;
  /** True khi model bắt đầu gửi content (deltas). Avatar nên 'talking'. */
  isSpeaking: boolean;
  sessionId: string | null;
  sendMessage: (text: string, displayText?: string) => Promise<void>;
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
  requestGps: async () => {},
  quota: null,
  refreshQuota: async () => {},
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
  askAboutAccessory: async () => {},
  dismissAccessoryHint: () => {},
  accessoryHintDismissed: false,
});

/** V26: quota chat (đếm theo IP cho khách chưa sở hữu búp bê). */
export interface ChatQuota {
  limit: number;
  used: number;
  remaining: number;
  windowHours: number;
  isOwner: boolean;
  /** true khi backend trả 423 GUEST_LIMIT_REACHED. */
  locked: boolean;
}

export function ChatProvider({ children }: { children: React.ReactNode }) {
  // Ngôn ngữ chat = ngôn ngữ của site (một nguồn sự thật: LanguageContext).
  const { language, setLanguage: setSiteLanguage } = useLanguage();
  const [gps, setGps] = useState<{ lat: number; lon: number } | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [isStreaming, setIsStreaming] = useState(false);
  const [isReasoning, setIsReasoning] = useState(false);
  const [isSpeaking, setIsSpeaking] = useState(false);
  const [sessions, setSessions] = useState<StoredSession[]>([]);
  // Ref (không phải state) để sendMessage không phải tạo lại khi đổi búp bê.
  const dollProductIdRef = useRef<string | null>(null);
  const setDollProductId = useCallback((productId: string | null) => { dollProductIdRef.current = productId; }, []);

  const refreshSessions = useCallback(() => {
    setSessions(listSessions());
  }, []);

  // Hydrate session messages from backend
  const hydrateSession = useCallback(async (sid: string) => {
    try {
      const res = await fetch(`${API_BASE}/chat/sessions/${sid}/messages`, {
        credentials: 'include',
      });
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

  // Load persisted session on mount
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
    // eslint-disable-next-line react-hooks/set-state-in-effect -- đồng bộ với localStorage (ngôn ngữ/phiên/lịch sử) — đọc dữ liệu chỉ có ở trình duyệt sau khi mount; đưa vào render sẽ lệch hydration SSR
    refreshSessions();
  }, [messages, sessionId, refreshSessions]);


  const setLanguage = useCallback((lang: Language) => {
    setSiteLanguage(lang);
    // Only reset session so next message is sent in the new language.
    // Messages remain visible so the user doesn't lose the conversation.
    setSessionId(null);
    localStorage.removeItem(STORAGE_SESSION);
  }, [setSiteLanguage]);

  const requestGps = useCallback(async () => {
    if (!('geolocation' in navigator)) {
      console.warn('Geolocation not supported');
      return;
    }
    return new Promise<void>((resolve) => {
      navigator.geolocation.getCurrentPosition(
        (pos) => {
          setGps({ lat: pos.coords.latitude, lon: pos.coords.longitude });
          resolve();
        },
        (err) => { console.warn('GPS denied', err); resolve(); },
        { enableHighAccuracy: false, timeout: 5000, maximumAge: 60000 }
      );
    });
  }, []);

  /** V26: quota state + refresh — load từ /chat/quota. */
  const [quota, setQuota] = useState<ChatQuota | null>(null);

  const refreshQuota = useCallback(async () => {
    try {
      const res = await fetch(`${API_BASE}/chat/quota`, { credentials: 'include' });
      if (!res.ok) {
        setQuota(null);
        return;
      }
      const data = await res.json() as { limit: number; used: number; remaining: number; windowHours: number; isOwner: boolean };
      setQuota({
        limit: data.limit,
        used: data.used,
        remaining: data.remaining,
        windowHours: data.windowHours,
        isOwner: data.isOwner,
        locked: data.remaining === 0,
      });
    } catch {
      setQuota(null);
    }
  }, []);

  const sendMessage = useCallback(async (text: string, displayText?: string) => {
    if (!text.trim() || isStreaming) return;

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
    setMessages((prev) => [
      ...prev,
      userMsg,
      { id: assistantId, role: 'assistant', content: '', timestamp: Date.now() },
    ]);
    setIsStreaming(true);
    setIsReasoning(true);  // bắt đầu: giả định model đang nghĩ
    setIsSpeaking(false);

    let accumulated = '';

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
      if (!res.ok || !res.body) throw new Error(`HTTP ${res.status}`);

      const reader = res.body.getReader();
      const decoder = new TextDecoder();
      let buffer = '';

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
                          action?: string; toolCalls?: string[];
                          content?: string;     // F-046: corrected_content event
                          quota?: { used: number; limit: number; remaining: number; windowResetsAt: string | null } } = {};
          try { payload = JSON.parse(dataLine); } catch { /* malformed line */ }

          if (eventName === 'reasoning') {
            // Model đang suy nghĩ — không tích luỹ, không hiển thị trong chat.
            // Avatar vẫn 'idle' (chỉ hiện "đang nghĩ..." label).
          } else if (eventName === 'content') {
            // React 18 batch tất cả setState trong async callback (SSE loop) →
            // isSpeaking không commit cho đến khi stream kết thúc, nên avatar
            // KHÔNG chuyển sang 'talking' trong lúc đang trả lời. flushSync ép
            // React render ngay từng event content đầu tiên.
            const wasFirstContent = !accumulated;
            if (wasFirstContent) {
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
          } else if (eventName === 'done') {
            setIsReasoning(false);
            setIsSpeaking(false);
            setMessages((prev) => prev.map((m) =>
              m.id === assistantId
                ? {
                    ...m,
                    tags: payload.action ? payload.action.split(',') : [],
                    toolCalls: payload.toolCalls,
                  }
                : m,
            ));
            if (!sessionId && payload.sessionId) {
              setSessionId(payload.sessionId);
              localStorage.setItem(STORAGE_SESSION, payload.sessionId);
            }
          } else if (eventName === 'corrected_content') {
            // F-046: replace streaming bubble with segmenter-corrected text.
            // Sent AFTER all `content` deltas (i.e., just before `done`). The user
            // sees raw stuck-word text during streaming, then it gets replaced with
            // the underthesea-segmented version (proper Vietnamese word boundaries).
            const corrected = payload.content;
            if (typeof corrected === 'string' && corrected.length > 0) {
              setMessages((prev) => prev.map((m) =>
                m.id === assistantId ? { ...m, content: corrected } : m,
              ));
            }
          } else if (eventName === 'error') {
            throw new Error(payload.message ?? 'Stream error');
          }

          boundary = buffer.indexOf('\n\n');
        }
      }
    } catch (err) {
      setIsReasoning(false);
      setIsSpeaking(false);
      // Append error message in place of empty assistant message if nothing streamed,
      // else push a separate system message.
      setMessages((prev) => {
        const assistant = prev.find((m) => m.id === assistantId);
        if (assistant && assistant.content === '') {
          return prev.map((m) =>
            m.id === assistantId
              ? { ...m, role: 'system' as const, content: tr(language).chat.connectionLost }
              : m,
          );
        }
        return [
          ...prev,
          {
            id: crypto.randomUUID(),
            role: 'system' as const,
            content: tr(language).chat.connectionLost,
            timestamp: Date.now(),
          },
        ];
      });
      console.warn('[ChatContext] sendMessage error:', err);
      // V26: bắt GUEST_LIMIT_REACHED → khoá input + refresh.
      if (typeof err === 'object' && err && 'code' in err && (err as { code?: string }).code === 'GUEST_LIMIT_REACHED') {
        setQuota((prev) => prev ? { ...prev, locked: true, remaining: 0 } : prev);
        void refreshQuota();
      }
    } finally {
      setIsStreaming(false);
      setIsReasoning(false);
      setIsSpeaking(false);
    }
  }, [language, gps, sessionId, isStreaming, refreshQuota]);

  const clearChat = useCallback(() => {
    setMessages([]);
    setSessionId(null);
    localStorage.removeItem(STORAGE_SESSION);
  }, []);

  /** Load a session by id from local history; returns true if found. */
  const loadSession = useCallback((id: string): boolean => {
    const stored = listSessions().find((s) => s.id === id);
    if (!stored) return false;
    setMessages(stored.messages);
    setSessionId(stored.id);
    localStorage.setItem(STORAGE_SESSION, stored.id);
    return true;
  }, []);

  /** Delete a session from local history (does not affect current messages). */
  const removeSessionById = useCallback((id: string) => {
    removeSession(id);
    refreshSessions();
  }, [refreshSessions]);

  /** Start a brand-new chat — clears messages + session. */
  const startNewChat = useCallback(() => {
    setMessages([]);
    setSessionId(null);
    localStorage.removeItem(STORAGE_SESSION);
  }, []);

  /** V-32.9b: ghi timestamp dismiss + set state → hint dot ẩn ngay. Persist 30 ngày. */
  const dismissAccessoryHint = useCallback(() => {
    const ts = Date.now();
    localStorage.setItem(STORAGE_HINT_DISMISSED, String(ts));
    setAccessoryHintDismissed(true);
  }, []);

  // V-32.9: Auto-ask câu hỏi theo hot-zone accessory được chạm.
  // V-32.9d: gửi retrieval prompt đầy đủ cho LLM, NHƯNG chat chỉ hiện
  //   display name "Áo dài" / "Nón lá" / "Dây đeo eo" thay vì prompt dài.
  // Vì askAboutAccessory gọi sendMessage (đã có isStreaming + quota guard),
  // không cần guard lặp lại.
  // V-32.9b: tap-zone = user đã "khám phá" tính năng → tự động dismiss hint dot.
  const askAboutAccessory = useCallback(async (key: AccessoryKey) => {
    dismissAccessoryHint();
    const prompt = getAccessoryPrompt(key, language);
    const label = getAccessoryDisplay(key, language);
    await sendMessage(prompt, label);
  // sendMessage captured đã ổn định (useCallback ref), language lấy từ closure.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [sendMessage, language, dismissAccessoryHint]);

  return (
    <ChatContext.Provider value={{
      language, setLanguage, gps, requestGps,
      messages, isStreaming, isReasoning, isSpeaking, sessionId, sendMessage, clearChat,
      sessions, refreshSessions, loadSession, removeSessionById, startNewChat, setDollProductId,
      askAboutAccessory, dismissAccessoryHint, accessoryHintDismissed,
      quota, refreshQuota,
    }}>
      {children}
    </ChatContext.Provider>
  );
}

export const useChat = () => useContext(ChatContext);