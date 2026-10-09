import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { MessageBubble } from '../MessageBubble';

jest.mock('../../../context/ChatContext', () => ({
  useChat: jest.fn(),
}));

import { useChat } from '../../../context/ChatContext';
const useChatMock = useChat as jest.Mock;

beforeEach(() => {
  useChatMock.mockReturnValue({
    language: 'vi',
    messages: [] as { id: string; role: string }[],
    isStreaming: false,
  });
});

const baseMsg = { id: '1', timestamp: Date.now() };

describe('MessageBubble', () => {
  it('renders user message right-aligned with silk background', () => {
    render(<MessageBubble message={{ ...baseMsg, role: 'user', content: 'Xin chào' }} />);
    const wrap = screen.getByText('Xin chào').closest('div.flex');
    expect(wrap).toHaveClass('justify-end');
  });

  it('renders assistant message left-aligned with lotus glass', () => {
    render(<MessageBubble message={{ ...baseMsg, role: 'assistant', content: 'Chào bạn' }} />);
    const wrap = screen.getByText('Chào bạn').closest('div.flex');
    expect(wrap).toHaveClass('justify-start');
  });

  it('strips action tags from display content and renders them as chips', () => {
    render(<MessageBubble message={{ ...baseMsg, role: 'assistant', content: 'Chào bạn! [WAVE] [SMILE]' }} />);
    expect(screen.getByText(/Chào bạn!/)).toBeInTheDocument();
    expect(screen.getByText('Chào bạn!').textContent).not.toContain('[WAVE]');
    expect(screen.getByTitle('WAVE')).toHaveTextContent('👋');
    expect(screen.getByTitle('SMILE')).toHaveTextContent('😊');
  });

  it('renders system message centered with warning style', () => {
    render(<MessageBubble message={{ ...baseMsg, role: 'system', content: 'Connection lost' }} />);
    expect(screen.getByText('Connection lost').closest('div')).toHaveClass('text-center');
  });

  it('renders collapsible tool calls when present', () => {
    render(<MessageBubble message={{ ...baseMsg, role: 'assistant', content: 'OK', toolCalls: ['get_nearby_partners'] }} />);
    expect(screen.getByText('Nguồn')).toBeInTheDocument();
  });

  it('applies animate-pulse-glow when this message is the actively-streaming assistant one', () => {
    const msg = { ...baseMsg, role: 'assistant', content: 'Xin chào' };
    useChatMock.mockReturnValue({
      language: 'vi',
      messages: [msg],
      isStreaming: true,
    });
    const { container } = render(<MessageBubble message={msg} />);
    expect(container.querySelector('.animate-pulse-glow')).toBeInTheDocument();
    // Caret blink cũng xuất hiện khi đang stream.
    expect(container.querySelector('.animate-caret-blink')).toBeInTheDocument();
  });

  it('does NOT show caret when this is the streaming message but stream has ended', () => {
    const msg = { ...baseMsg, role: 'assistant', content: 'Xong rồi' };
    useChatMock.mockReturnValue({
      language: 'vi',
      messages: [msg],
      isStreaming: false,
    });
    const { container } = render(<MessageBubble message={msg} />);
    expect(container.querySelector('.animate-caret-blink')).not.toBeInTheDocument();
  });

  it('shows full content immediately when stream has ended', () => {
    // Snapshot khi stream done: toàn bộ content hiển thị không bị cắt cụt.
    useChatMock.mockReturnValue({
      language: 'vi',
      messages: [{ ...baseMsg, role: 'assistant', content: 'Hoàn thành' }],
      isStreaming: false,
    });
    render(<MessageBubble message={{ ...baseMsg, role: 'assistant', content: 'Hoàn thành' }} />);
    expect(screen.getByText('Hoàn thành')).toBeInTheDocument();
  });
});
