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

  const guest = { mode: 'guest_demo', limit: 10, remaining: 0, resetAt: null, locked: true };

  it('khách còn lượt: gửi câu hỏi thật như thành viên', () => {
    const useChatMock = jest.requireMock<{ useChat: jest.Mock }>('../../../context/ChatContext').useChat;
    useChatMock.mockReturnValue({ isStreaming: false, language: 'vi', quota: { ...guest, remaining: 4, locked: false } });
    const onSend = jest.fn();
    render(<CompanionInput onSend={onSend} />);
    const input = screen.getByPlaceholderText('Hỏi Nàng Tấm về Hà Nội…');
    fireEvent.change(input, { target: { value: 'Phở ở đâu ngon?' } });
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter' });
    expect(onSend).toHaveBeenCalledWith('Phở ở đâu ngon?');
    expect(savePendingChat).not.toHaveBeenCalled();
  });

  it('khách hết lượt: ô nhập mời đăng nhập; Enter lưu câu hỏi để gửi sau khi đăng nhập, không gọi AI', () => {
    const useChatMock = jest.requireMock<{ useChat: jest.Mock }>('../../../context/ChatContext').useChat;
    useChatMock.mockReturnValue({ isStreaming: false, language: 'vi', quota: guest });
    jest.spyOn(console, 'error').mockImplementation(() => {}); // jsdom: "Not implemented: navigation"
    const onSend = jest.fn();
    render(<CompanionInput onSend={onSend} />);
    const input = screen.getByPlaceholderText('Vui lòng đăng nhập để trò chuyện với Nàng Tấm');
    fireEvent.change(input, { target: { value: 'Phở ở đâu ngon?' } });
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter' });
    expect(onSend).not.toHaveBeenCalled();
    expect(savePendingChat).toHaveBeenCalledWith('Phở ở đâu ngon?');
  });

  it('khách hết lượt: nút gửi bấm được cả khi chưa gõ gì (sang đăng nhập)', () => {
    const useChatMock = jest.requireMock<{ useChat: jest.Mock }>('../../../context/ChatContext').useChat;
    useChatMock.mockReturnValue({ isStreaming: false, language: 'vi', quota: guest });
    render(<CompanionInput onSend={jest.fn()} />);
    expect(screen.getByRole('button', { name: /đăng nhập/i })).toBeEnabled();
  });
});
