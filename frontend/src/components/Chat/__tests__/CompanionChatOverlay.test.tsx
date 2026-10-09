import { render, screen } from '@testing-library/react';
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
    expect(screen.getByText(/Xin chào! Mình là Nàng Tấm/i)).toBeInTheDocument();
  });

  it('renders suggestion chips in empty state', () => {
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.getByText(/Phở nào ngon/i)).toBeInTheDocument();
  });

  it('V3-024: khách (guest_demo) chỉ thấy lời chào, chip gợi ý nhường chỗ cho chip demo', () => {
    useChatMock.mockReturnValue({
      messages: [],
      isStreaming: false,
      language: 'vi',
      quota: { mode: 'guest_demo' },
    } as never);
    render(<CompanionChatOverlay onSuggestionClick={jest.fn()} />);
    expect(screen.getByText(/Xin chào! Mình là Nàng Tấm/i)).toBeInTheDocument();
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
    expect(screen.getByText('Hello Nàng Tấm')).toBeInTheDocument();
    expect(screen.getByText('Chào bạn!')).toBeInTheDocument();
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
});