export type Language = 'vi' | 'en';

export interface ChatMessage {
  id: string;
  role: 'user' | 'assistant' | 'system';
  content: string;
  tags?: string[];
  toolCalls?: string[];
  kbSources?: string[];
  /** Ngôn ngữ câu trả lời do server đoán từ câu hỏi (có thể khác ngôn ngữ trang) — chọn giọng đọc TTS. */
  language?: 'vi' | 'en';
  timestamp: number;
}

export interface ChatSessionInfo {
  sessionId: string;
}

export interface ChatSendResponse {
  content: string;
  tags?: string[];
  toolCalls?: string[];
  sessionId: string;
}