import { act, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { CompanionChatOverlay } from '../CompanionChatOverlay';

// Mock react-markdown to plain render — full markdown tested manually in browser
jest.mock('react-markdown', () => ({
  __esModule: true,
  default: ({ children }: { children: string }) => <div data-testid="markdown">{children}</div>,
}));

const useChatMock = jest.fn((): unknown => ({
  messages: [],
  isStreaming: false,
  language: 'vi',
  quota: { mode: 'member_trial' },
}));

jest.mock('../../../context/ChatContext', () => ({
  useChat: () => useChatMock(),
}));

describe('CompanionChatOverlay', () => {
  beforeEach(() => {
    useChatMock.mockReturnValue({
      messages: [],
      isStreaming: false,
      language: 'vi',
      quota: { mode: 'member_trial' },
    } as never);
  });

  it('renders welcome message in Vietnamese when empty', () => {
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.getByTestId('welcome-bubble')).toHaveTextContent(/Xin chào! Mình là Nàng Tấm/i);
  });

  it('renders suggestion chips in empty state', () => {
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.getByText(/Phở nào ngon/i)).toBeInTheDocument();
  });

  it('thành viên: chip đầu "Nàng Tấm làm được gì?" trả lời soạn sẵn (không gửi AI)', () => {
    const sendMessage = jest.fn();
    const onSuggestionClick = jest.fn();
    useChatMock.mockReturnValue({ messages: [], isStreaming: false, language: 'vi', quota: { mode: 'member_trial' }, sendMessage } as never);
    render(<CompanionChatOverlay onSuggestionClick={onSuggestionClick} />);
    const chip = screen.getByTestId('about-tam-chip');
    expect(chip).toHaveTextContent('Nàng Tấm làm được gì?');
    act(() => { chip.click(); });
    expect(sendMessage).toHaveBeenCalledWith('Nàng Tấm làm được gì?', expect.stringContaining('Kể chuyện lịch sử'));
    expect(onSuggestionClick).not.toHaveBeenCalled();
  });

  it('V3-024: khách (guest_demo) chỉ thấy lời chào, chip gợi ý nhường chỗ cho chip demo', () => {
    useChatMock.mockReturnValue({
      messages: [],
      isStreaming: false,
      language: 'vi',
      quota: { mode: 'guest_demo' },
    } as never);
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.getByTestId('welcome-bubble')).toHaveTextContent(/Xin chào! Mình là Nàng Tấm/i);
    expect(screen.queryByText(/Phở nào ngon/i)).not.toBeInTheDocument();
  });

  it('renders messages from chat context', () => {
    useChatMock.mockReturnValue({
      messages: [
        { id: '1', role: 'user', content: 'Hello Nàng Tấm' },
        { id: '2', role: 'assistant', content: 'Chào bạn!' },
      ] as never,
      isStreaming: false,
      language: 'vi',
    });
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.getByTestId('bubble-user')).toHaveTextContent('Hello Nàng Tấm');
    expect(screen.getByText('Chào bạn!')).toBeInTheDocument();
  });

  it('types a new answer gradually, even after the stream has ended', () => {
    jest.useFakeTimers();
    const answer = 'Hồ Gươm gắn với truyền thuyết vua Lê Lợi trả gươm cho Rùa Vàng.';
    const user = { id: '1', role: 'user', content: 'Kể chuyện hồ Gươm' };
    useChatMock.mockReturnValue({ messages: [user, { id: '2', role: 'assistant', content: '' }] as never, isStreaming: true, language: 'vi' });
    const { rerender } = render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);

    // Cả câu tới trong 1 delta rồi stream kết thúc ngay — trước đây hiện cả câu một lúc.
    useChatMock.mockReturnValue({ messages: [user, { id: '2', role: 'assistant', content: answer }] as never, isStreaming: false, language: 'vi' });
    rerender(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    act(() => { jest.advanceTimersByTime(300); });
    const partial = screen.getByTestId('bubble-assistant').textContent ?? '';
    expect(partial.length).toBeGreaterThan(0);
    expect(partial.length).toBeLessThan(answer.length);

    act(() => { jest.advanceTimersByTime(3000); });
    expect(screen.getByTestId('bubble-assistant')).toHaveTextContent(answer);
    jest.useRealTimers();
  });

  it('không còn nút loa nghe lại (giọng đọc tự chạy 1 lần lúc trả lời)', () => {
    useChatMock.mockReturnValue({
      messages: [
        { id: '1', role: 'user', content: 'Hỏi' },
        { id: '2', role: 'assistant', content: 'Đáp xong' },
        { id: '3', role: 'system', content: 'Mất kết nối' },
        { id: '4', role: 'assistant', content: 'Đang stream' },
      ] as never,
      isStreaming: true,
      language: 'vi',
    });
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.queryAllByTestId('speak-button')).toHaveLength(0);
  });

  it('hides avatar action tags from the answer text', () => {
    useChatMock.mockReturnValue({
      messages: [{ id: '2', role: 'assistant', content: 'Bạn muốn nghe tiếp không? [POINT]\n\n[WAVE]' }] as never,
      isStreaming: false,
      language: 'vi',
    });
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    const bubble = screen.getByTestId('bubble-assistant');
    expect(bubble).toHaveTextContent('Bạn muốn nghe tiếp không?');
    expect(bubble.textContent).not.toMatch(/POINT|WAVE/);
  });

  it('ẩn dòng "Nguồn: …" / "Source: …" (dữ liệu cào, không hiện nguồn)', () => {
    useChatMock.mockReturnValue({
      messages: [{ id: '3', role: 'assistant', content: 'Áo tứ thân có bốn thân vải.\n\nNguồn: vi.wikipedia.org/wiki/Áo_tứ_thân.\n[SMILE]' }] as never,
      isStreaming: false,
      language: 'vi',
    });
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    const bubble = screen.getByTestId('bubble-assistant');
    expect(bubble).toHaveTextContent('Áo tứ thân có bốn thân vải.');
    expect(bubble.textContent).not.toMatch(/Nguồn|wikipedia/);
  });

  it('shows history answers in full immediately', () => {
    useChatMock.mockReturnValue({ messages: [{ id: '2', role: 'assistant', content: 'Câu trả lời cũ' }] as never, isStreaming: false, language: 'vi' });
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.getByTestId('bubble-assistant')).toHaveTextContent('Câu trả lời cũ');
  });

  it('shows thinking indicator when streaming', () => {
    useChatMock.mockReturnValue({
      messages: [{ id: '1', role: 'assistant', content: '' }] as never,
      isStreaming: true,
      language: 'vi',
    });
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.getByText(/Nàng Tấm đang suy nghĩ/i)).toBeInTheDocument();
  });

  it('hides thinking indicator once the answer starts arriving', () => {
    useChatMock.mockReturnValue({
      messages: [{ id: '1', role: 'assistant', content: 'The nón ba tầm is' }] as never,
      isStreaming: true,
      language: 'en',
    });
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.queryByTestId('streaming-indicator')).not.toBeInTheDocument();
  });
});
