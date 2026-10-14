import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import '@testing-library/jest-dom';
import { TextDecoder, TextEncoder } from 'util';
import { ChatProvider } from '../../../context/ChatContext';
import { PendingQuestionCard } from '../PendingQuestionCard';
import { savePendingChat } from '../../../lib/pendingChat';

let mockAuthenticated = false;
jest.mock('../../../context/AuthContext', () => ({ useAuth: () => ({ isAuthenticated: mockAuthenticated }) }));
jest.mock('../../../context/LanguageContext', () => ({ useLanguage: () => ({ language: 'vi', setLanguage: jest.fn() }) }));
jest.mock('../../../lib/tts', () => ({ feedSpeech: jest.fn() }));
jest.mock('../../../lib/analytics', () => ({ track: jest.fn() }));
jest.mock('../../../lib/clientLog', () => ({ reportClientError: jest.fn() }));

Object.assign(globalThis, { TextDecoder, TextEncoder });
if (!globalThis.crypto?.randomUUID) {
  Object.defineProperty(globalThis, 'crypto', { value: { randomUUID: () => Math.random().toString(36).slice(2) } });
}

const KEY = 'vitale:pendingChat';
const QUESTION = 'Phở ở đâu ngon?';
let mode: 'guest_demo' | 'member_trial' = 'member_trial';
let streamStatus = 200;
const fetchMock = jest.fn();

/** Body SSE tối thiểu: 1 sự kiện content + done. */
const sseBody = () => {
  const chunks = [new TextEncoder().encode('event: content\ndata: {"delta":"Chào"}\n\nevent: done\ndata: {}\n\n')];
  return { getReader: () => ({ read: async () => (chunks.length ? { done: false, value: chunks.shift() } : { done: true, value: undefined }) }) };
};

beforeEach(() => {
  localStorage.clear();
  sessionStorage.clear();
  mockAuthenticated = false;
  mode = 'member_trial';
  streamStatus = 200;
  fetchMock.mockReset();
  fetchMock.mockImplementation(async (url: string) => {
    if (url.endsWith('/chat/quota')) {
      return { ok: true, status: 200, json: async () => ({ mode, limit: mode === 'guest_demo' ? null : 3, remaining: mode === 'guest_demo' ? null : 3, resetAt: null }) };
    }
    if (url.endsWith('/chat/stream')) {
      return streamStatus === 200
        ? { ok: true, status: 200, body: sseBody() }
        : { ok: false, status: streamStatus, body: null, json: async () => ({ errorCode: 'AI_SERVICE_UNAVAILABLE' }) };
    }
    return { ok: false, status: 404, json: async () => ({}) };
  });
  global.fetch = fetchMock as unknown as typeof fetch;
});

const streamCalls = () => fetchMock.mock.calls.filter(([u]) => String(u).endsWith('/chat/stream'));
const renderCard = () => render(<ChatProvider><PendingQuestionCard /></ChatProvider>);

describe('PendingQuestionCard + ChatContext (V4-05)', () => {
  it('khách ⇒ đăng nhập: KHÔNG tự gửi, hiện thẻ', async () => {
    mode = 'guest_demo';
    savePendingChat(QUESTION);
    const { rerender } = renderCard();
    await waitFor(() => expect(fetchMock).toHaveBeenCalled());
    expect(screen.queryByText('Câu hỏi của bạn')).not.toBeInTheDocument();

    mode = 'member_trial';
    mockAuthenticated = true;
    rerender(<ChatProvider><PendingQuestionCard /></ChatProvider>);

    expect(await screen.findByText('Câu hỏi của bạn')).toBeInTheDocument();
    expect(screen.getByText(`“${QUESTION}”`)).toBeInTheDocument();
    expect(streamCalls()).toHaveLength(0);
  });

  it('bấm Hỏi ⇒ gửi đúng 1 lần, xoá câu chờ, thẻ biến mất', async () => {
    savePendingChat(QUESTION);
    renderCard();
    const ask = await screen.findByRole('button', { name: 'Hỏi Nàng Tấm' });

    fireEvent.click(ask);

    await waitFor(() => expect(streamCalls()).toHaveLength(1));
    expect(JSON.parse(streamCalls()[0][1].body).message).toBe(QUESTION);
    await waitFor(() => expect(screen.queryByText('Câu hỏi của bạn')).not.toBeInTheDocument());
    expect(localStorage.getItem(KEY)).toBeNull();
  });

  it('gửi lỗi ⇒ câu được lưu lại, thẻ hiện lại', async () => {
    streamStatus = 503;
    savePendingChat(QUESTION);
    renderCard();

    fireEvent.click(await screen.findByRole('button', { name: 'Hỏi Nàng Tấm' }));

    await waitFor(() => expect(streamCalls()).toHaveLength(1));
    expect(await screen.findByRole('button', { name: 'Hỏi Nàng Tấm' })).toBeInTheDocument();
    expect(JSON.parse(localStorage.getItem(KEY)!).text).toBe(QUESTION);
  });

  it('bấm Bỏ ⇒ xoá key, không gửi', async () => {
    savePendingChat(QUESTION);
    renderCard();

    fireEvent.click(await screen.findByRole('button', { name: 'Bỏ' }));

    expect(localStorage.getItem(KEY)).toBeNull();
    expect(screen.queryByText('Câu hỏi của bạn')).not.toBeInTheDocument();
    expect(streamCalls()).toHaveLength(0);
  });

  it('tab khác đã hỏi (sự kiện storage) ⇒ thẻ ở tab này biến mất', async () => {
    savePendingChat(QUESTION);
    renderCard();
    await screen.findByText('Câu hỏi của bạn');

    localStorage.removeItem(KEY);
    act(() => { window.dispatchEvent(new StorageEvent('storage', { key: KEY })); });

    await waitFor(() => expect(screen.queryByText('Câu hỏi của bạn')).not.toBeInTheDocument());
  });
});
