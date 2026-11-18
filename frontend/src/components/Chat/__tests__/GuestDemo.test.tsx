import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { GuestDemo } from '../GuestDemo';

const useChatMock = jest.fn();
jest.mock('../../../context/ChatContext', () => ({ useChat: () => useChatMock() }));
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi', setLanguage: () => {}, isLoaded: true }),
}));

const chat = (quota: object | null) => ({ quota });

describe('GuestDemo — thanh hết lượt của khách', () => {
  it('khách còn lượt: không chip demo, không thanh đếm', () => {
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: 10, remaining: 9, resetAt: null, locked: false }));
    const { container } = render(<GuestDemo />);
    expect(container).toBeEmptyDOMElement();
  });

  it('khách hết lượt: mời đăng nhập', () => {
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: 10, remaining: 0, resetAt: null, locked: true }));
    render(<GuestDemo />);
    expect(screen.getByTestId('guest-quota-bar')).toHaveTextContent('Bạn đã dùng hết 10 câu hỏi miễn phí');
    expect(screen.getByRole('button', { name: 'Đăng nhập' })).toBeInTheDocument();
  });

  it('thành viên hết lượt: không hiện (đã có lớp khoá riêng)', () => {
    useChatMock.mockReturnValue(chat({ mode: 'member_trial', limit: 5, remaining: 0, resetAt: null, locked: true }));
    const { container } = render(<GuestDemo />);
    expect(container).toBeEmptyDOMElement();
  });
});
