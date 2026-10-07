'use client';
import { tr } from '../lib/i18n';
import { useLanguage } from './LanguageContext';
import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import { flushSync } from 'react-dom';
import type { ChatMessage, Language } from '@/types/chat';
import type { QuotaStatus } from '@/lib/api/quota';
import { getQuotaGreeting } from '@/lib/api/quota';
import {
  listSessions,
  saveSession as persistSession,
  deleteSession as removeSession,
  type StoredSession,
} from '@/components/Chat/chatHistory';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
const STORAGE_SESSION = 'vitale_chat_session_id';

interface ChatContextValue {
  language: Language;
  setLanguage: (lang: Language) => void;
  gps: { lat: number; lon: number } | null;
  requestGps: () => Promise<void>;
  messages: ChatMessage[];
  /** True từ khi gọi sendMessage cho tới khi stream kết thúc (success/error). */
  isStreaming: boolean;
  /** True trong khi model đang suy nghĩ (chỉ nhận reasoning events, chưa có content). */
  isReasoning: boolean;
  /** True khi model bắt đầu gửi content (deltas). Avatar nên 'talking'. */
  isSpeaking: boolean;
  sessionId: string | null;
  sendMessage: (text: string) => Promise<void>;
  clearChat: () => void;
  /** Local list of past sessions (newest first). */
  sessions: StoredSession[];
  refreshSessions: () => void;
  loadSession: (id: string) => boolean;
  removeSessionById: (id: string) => void;
  startNewChat: () => void;
  /** Latest quota status (updated from SSE `done` event quota payload). */
  quotaStatus: QuotaStatus | null;
  /** Set when SSE `error` event has errorCode === 'QUOTA_EXCEEDED'; consumer renders the modal. */
  quotaExhausted: QuotaStatus | null;
  clearQuotaExhausted: () => void;
  /** Plan 3: append an ephemeral assistant greeting bubble (no DB persist). */
  requestGreeting: () => Promise<void>;
}

const ChatContext = createContext<ChatContextValue>({
  language: 'vi',
  setLanguage: () => {},
  gps: null,
  requestGps: async () => {},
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
  quotaStatus: null,
  quotaExhausted: null,
  clearQuotaExhausted: () => {},
  requestGreeting: async () => {},
});

export function ChatProvider({ children }: { children: React.ReactNode }) {
  // Ngôn ngữ chat = ngôn ngữ của site (một nguồn sự thật: LanguageContext).
  const { language, setLanguage: setSiteLanguage } = useLanguage();
  const [gps, setGps] = useState<{ lat: number; lon: number } | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [isStreaming, setIsStreaming] = useState(false);
  const [isReasoning, setIsReasoning] = useState(false);
  const [isSpeaking, setIsSpeaking] = useState(false);
  const [quotaStatus, setQuotaStatus] = useState<QuotaStatus | null>(null);
  const [quotaExhausted, setQuotaExhausted] = useState<QuotaStatus | null>(null);
  const [sessions, setSessions] = useState<StoredSession[]>([]);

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

  const sendMessage = useCallback(async (text: string) => {
    if (!text.trim() || isStreaming) return;

    const userMsg: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: text,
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
                          errorCode?: string; used?: number; limit?: number;
                          windowResetsAt?: string | null;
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
            if (!sessionId && payload.sessionId) {
              setSessionId(payload.sessionId);
              localStorage.setItem(STORAGE_SESSION, payload.sessionId);
            }
            // Task 14: backend's done event may carry a `quota` sub-object.
            if (payload.quota) {
              setQuotaStatus({
                used: payload.quota.used,
                limit: payload.quota.limit,
                remaining: payload.quota.remaining,
                windowStartedAt: null,
                windowResetsAt: payload.quota.windowResetsAt,
                isPremium: false,
                isRegistered: false,
                isAnonymous: false,
              });
            }
          } else if (eventName === 'error') {
            // Task 14: quota-exhausted SSE error has errorCode === 'QUOTA_EXCEEDED'.
            if (payload.errorCode === 'QUOTA_EXCEEDED') {
              setQuotaExhausted({
                used: payload.used ?? 0,
                limit: payload.limit ?? 0,
                remaining: 0,
                windowStartedAt: null,
                windowResetsAt: payload.windowResetsAt ?? null,
                isPremium: false,
                isRegistered: false,
                isAnonymous: false,
              });
            }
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
    } finally {
      setIsStreaming(false);
      setIsReasoning(false);
      setIsSpeaking(false);
    }
  }, [language, gps, sessionId, isStreaming]);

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

  const clearQuotaExhausted = useCallback(() => setQuotaExhausted(null), []);

  /**
   * Plan 3 / Task 5: ephemeral greeting.
   * Calls POST /api/v1/quota/greeting and appends an assistant message.
   * The greeting is NOT persisted to chat history (the backend doesn't even
   * see it as a chat turn), and is NOT counted toward the quota.
   */
  const requestGreeting = useCallback(async () => {
    try {
      const greeting = await getQuotaGreeting();
      setMessages((prev) => [
        ...prev,
        {
          id: crypto.randomUUID(),
          role: 'assistant' as const,
          content: greeting.message,
          timestamp: Date.now(),
        },
      ]);
    } catch (err) {
      console.warn('[ChatContext] greeting request failed:', err);
    }
  }, []);

  return (
    <ChatContext.Provider value={{
      language, setLanguage, gps, requestGps,
      messages, isStreaming, isReasoning, isSpeaking, sessionId, sendMessage, clearChat,
      sessions, refreshSessions, loadSession, removeSessionById, startNewChat,
      quotaStatus, quotaExhausted, clearQuotaExhausted, requestGreeting,
    }}>
      {children}
    </ChatContext.Provider>
  );
}

export const useChat = () => useContext(ChatContext);