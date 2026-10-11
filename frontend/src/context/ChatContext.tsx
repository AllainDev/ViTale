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
import { ApiError } from '@/lib/api';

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
      if (!res.ok) {
        // V-033: giữ errorCode (vd GUEST_LIMIT_REACHED) để nhánh catch bên dưới khoá input.
        const body = await res.json().catch(() => ({})) as { errorCode?: string; message?: string };
        throw new ApiError(res.status, body.message ?? `HTTP ${res.status}`, body.errorCode);
      }
      if (!res.body) throw new Error('Empty stream body');

      await consumeSseStream(res.body.getReader(), assistantId);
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

  /**
   * V-32.9f — Shared SSE consumer. Used by both /chat/stream (LLM) and
   * /chat/accessory/{key} (KB-direct quick answer). Same SSE event schema
   * (`event: content\ndata: {delta:"x"}\n\n` + `event: done`) on both endpoints.
   */
  const consumeSseStream = useCallback(async (
    reader: ReadableStreamDefaultReader<Uint8Array>,
    assistantId: string,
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
                          action?: string; toolCalls?: string[];
                          content?: string;     // F-046: corrected_content event
                          source?: string;     // V-32.9f: KB row source for quick answer
                          quickAnswer?: boolean; // V-32.9f: phân biệt KB vs LLM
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
    if (isStreaming) return;

    const userMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: label,
      timestamp: Date.now(),
    };
    const assistantId = crypto.randomUUID();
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
        // Remove the empty assistant placeholder
        setMessages((prev) => prev.filter((m) => m.id !== assistantId));
        await sendMessage(fallbackPrompt, label);
        return;
      }
      if (!res.ok || !res.body) throw new Error(`HTTP ${res.status}`);

      await consumeSseStream(res.body.getReader(), assistantId);
      quickAnswerOk = true;
    } catch (err) {
      console.warn(`[ChatContext] quick accessory ${key} failed; attempting fallback`, err);
      // Nếu quick path fail (network, parser, etc.) → fallback to LLM.
      setIsStreaming(false);
      setIsReasoning(false);
      try {
        setMessages((prev) => prev.filter((m) => m.id !== assistantId));
        const fallbackPrompt = getAccessoryPrompt(key, language);
        await sendMessage(fallbackPrompt, label);
        return;
      } catch (fallbackErr) {
        console.warn('[ChatContext] accessory LLM fallback also failed:', fallbackErr);
      }
    } finally {
      if (quickAnswerOk) {
        setIsStreaming(false);
        setIsReasoning(false);
        setIsSpeaking(false);
      }
    }
  }, [isStreaming, language, consumeSseStream, sendMessage]);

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
      sessions, refreshSessions, loadSession, removeSessionById, startNewChat, setDollProductId,
      askAboutAccessory, dismissAccessoryHint, accessoryHintDismissed,
      quota, refreshQuota,
    }}>
      {children}
    </ChatContext.Provider>
  );
}

export const useChat = () => useContext(ChatContext);