import { render, screen, fireEvent } from '@testing-library/react';
import '@testing-library/jest-dom';
import { CompanionInput } from '../CompanionInput';

jest.mock('../../../context/ChatContext', () => ({
  useChat: jest.fn(() => ({ isStreaming: false, language: 'vi', quota: { mode: 'member_trial', limit: 5, remaining: 5, resetAt: null, locked: false } })),
}));
const savePendingChat = jest.fn();
jest.mock('../../../lib/pendingChat', () => ({ savePendingChat: (t: string) => savePendingChat(t) }));

describe('CompanionInput', () => {
  it('renders Vietnamese placeholder when language is vi', () => {
    render(<CompanionInput onSend={jest.fn()} />);
    expect(screen.getByPlaceholderText(/Hỏi Nàng Tấm về Hà Nội/i)).toBeInTheDocument();
  });

  it('calls onSend when Enter pressed with non-empty text', () => {
    const onSend = jest.fn();
    render(<CompanionInput onSend={onSend} />);
    const input = screen.getByPlaceholderText(/Hỏi Nàng Tấm/i);
    fireEvent.change(input, { target: { value: 'Xin chào' } });
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter' });
    expect(onSend).toHaveBeenCalledWith('Xin chào');
  });

  it('calls onSend when send button clicked', () => {
    const onSend = jest.fn();
    render(<CompanionInput onSend={onSend} />);
    const input = screen.getByPlaceholderText(/Hỏi Nàng Tấm/i);
    fireEvent.change(input, { target: { value: 'Hello' } });
    fireEvent.click(screen.getByRole('button', { name: /gửi/i }));
    expect(onSend).toHaveBeenCalledWith('Hello');
  });

  it('does not call onSend when input is empty', () => {
    const onSend = jest.fn();
    render(<CompanionInput onSend={onSend} />);
    fireEvent.click(screen.getByRole('button', { name: /gửi/i }));
    expect(onSend).not.toHaveBeenCalled();
  });

  it('disables input when isStreaming is true', () => {
    // Re-render with isStreaming mocked via mockReturnValueOnce pattern
    const useChatMock = jest.requireMock<{ useChat: jest.Mock }>('../../../context/ChatContext').useChat;
    useChatMock.mockReturnValueOnce({ isStreaming: true, language: 'vi' });
    render(<CompanionInput onSend={jest.fn()} />);
    const input = screen.getByPlaceholderText(/Hỏi Nàng Tấm/i);
    expect(input).toBeDisabled();
  });

  it('ô nhập được liên kết với một label thật (TASK-23 B)', () => {
    const { container } = render(<CompanionInput onSend={jest.fn()} />);
    // getByLabelText tìm qua <label htmlFor> hoặc aria-label — phải trỏ cùng một ô
    const input = screen.getByLabelText('Nhập câu hỏi cho Nàng Tấm');
    expect(input.tagName).toBe('INPUT');
    expect(input).toHaveAttribute('id', 'chat-input');
    const label = container.querySelector('label[for="chat-input"]');
    expect(label).toHaveTextContent('Nhập câu hỏi cho Nàng Tấm');
    expect(label).toHaveClass('sr-only');
  });

  const guest = (remaining: number) => ({ mode: 'guest_demo', limit: 3, remaining, resetAt: null, locked: remaining === 0 });

  it('khách còn lượt: Enter gửi câu hỏi thật (không bắt đăng nhập)', () => {
    const useChatMock = jest.requireMock<{ useChat: jest.Mock }>('../../../context/ChatContext').useChat;
    useChatMock.mockReturnValue({ isStreaming: false, language: 'vi', quota: guest(2) });
    const onSend = jest.fn();
    render(<CompanionInput onSend={onSend} />);
    const input = screen.getByPlaceholderText(/Hỏi Nàng Tấm về Hà Nội/i);
    fireEvent.change(input, { target: { value: 'Phở ở đâu ngon?' } });
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter' });
    expect(onSend).toHaveBeenCalledWith('Phở ở đâu ngon?');
    expect(savePendingChat).not.toHaveBeenCalled();
  });

  it('khách hết lượt: Enter lưu câu hỏi để gửi sau khi đăng nhập, không gọi AI', () => {
    const useChatMock = jest.requireMock<{ useChat: jest.Mock }>('../../../context/ChatContext').useChat;
    useChatMock.mockReturnValue({ isStreaming: false, language: 'vi', quota: guest(0) });
    jest.spyOn(console, 'error').mockImplementation(() => {}); // jsdom: "Not implemented: navigation"
    const onSend = jest.fn();
    render(<CompanionInput onSend={onSend} />);
    const input = screen.getByPlaceholderText(/Đăng nhập để trò chuyện/i);
    fireEvent.change(input, { target: { value: 'Câu thứ tư' } });
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter' });
    expect(onSend).not.toHaveBeenCalled();
    expect(savePendingChat).toHaveBeenCalledWith('Câu thứ tư');
  });
});
