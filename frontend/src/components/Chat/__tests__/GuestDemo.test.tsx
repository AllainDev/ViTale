import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { GuestDemo } from '../GuestDemo';

const useChatMock = jest.fn();
jest.mock('../../../context/ChatContext', () => ({ useChat: () => useChatMock() }));
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi', setLanguage: () => {}, isLoaded: true }),
}));

const chat = (quota: object | null) => ({ language: 'vi', sendMessage: jest.fn(), isStreaming: false, quota });

describe('GuestDemo — thanh lượt hỏi của khách', () => {
  it('còn lượt: hiện số câu còn lại + nút đăng nhập', () => {
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: 3, remaining: 2, resetAt: null, locked: false }));
    render(<GuestDemo />);
    expect(screen.getByTestId('guest-quota-bar')).toHaveTextContent('Còn 2/3 câu hỏi miễn phí hôm nay');
    expect(screen.getByRole('button', { name: 'Đăng nhập' })).toBeInTheDocument();
  });

  it('hết lượt: mời đăng nhập để trò chuyện tiếp', () => {
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: 3, remaining: 0, resetAt: null, locked: true }));
    render(<GuestDemo />);
    expect(screen.getByTestId('guest-quota-bar')).toHaveTextContent('Bạn đã dùng hết 3 câu hỏi miễn phí');
  });

  it('thành viên: không hiện thanh của khách', () => {
    useChatMock.mockReturnValue(chat({ mode: 'member_trial', limit: 10, remaining: 10, resetAt: null, locked: false }));
    render(<GuestDemo />);
    expect(screen.queryByTestId('guest-quota-bar')).not.toBeInTheDocument();
  });
});
