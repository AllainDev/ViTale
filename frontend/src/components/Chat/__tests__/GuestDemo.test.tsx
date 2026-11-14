import { fireEvent, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { GuestDemo } from '../GuestDemo';

const useChatMock = jest.fn();
jest.mock('../../../context/ChatContext', () => ({ useChat: () => useChatMock() }));
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi', setLanguage: () => {}, isLoaded: true }),
}));

const chat = (quota: object | null) => ({ language: 'vi', sendMessage: jest.fn(), isStreaming: false, quota });

describe('GuestDemo — hàng chip trên ô nhập', () => {
  it('khách: không còn hộp "Sign in", 4 chip demo, chip đầu "Nàng Tấm làm được gì?" (bỏ chip nón/áo)', () => {
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: null, remaining: null, resetAt: null, locked: false }));
    render(<GuestDemo />);
    expect(screen.queryByRole('button', { name: 'Đăng nhập' })).not.toBeInTheDocument();
    const buttons = screen.getAllByRole('button');
    expect(buttons.length).toBe(4);
    expect(buttons[0]).toHaveAccessibleName('Nàng Tấm làm được gì?');
    expect(screen.queryByTestId('accessory-chip-aoTuThan')).not.toBeInTheDocument();
  });

  it('khách: hỏi 3 câu soạn sẵn xong thì chip còn lại bị khoá', () => {
    sessionStorage.clear();
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: null, remaining: null, resetAt: null, locked: false }));
    render(<GuestDemo />);
    const buttons = screen.getAllByRole('button');
    buttons.slice(0, 3).forEach((b) => fireEvent.click(b));
    expect(buttons[3]).toBeDisabled();
  });

  it('khách có hạn mức hỏi thật: thanh đếm "Còn 7/10" + nút Đăng nhập; hết lượt thì đổi lời mời', () => {
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: 10, remaining: 7, resetAt: null, locked: false }));
    const { rerender } = render(<GuestDemo />);
    expect(screen.getByTestId('guest-quota-bar')).toHaveTextContent('Còn 7/10 câu hỏi miễn phí hôm nay');
    expect(screen.getByRole('button', { name: 'Đăng nhập' })).toBeInTheDocument();
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: 10, remaining: 0, resetAt: null, locked: true }));
    rerender(<GuestDemo />);
    expect(screen.getByTestId('guest-quota-bar')).toHaveTextContent('Bạn đã dùng hết 10 câu hỏi miễn phí');
  });

  it('thành viên: không có hàng chip nào', () => {
    useChatMock.mockReturnValue(chat({ mode: 'member_trial', limit: 5, remaining: 5, resetAt: null, locked: false }));
    const { container } = render(<GuestDemo />);
    expect(container).toBeEmptyDOMElement();
  });
});
