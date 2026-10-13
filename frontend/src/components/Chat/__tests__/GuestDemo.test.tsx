import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { GuestDemo } from '../GuestDemo';

const useChatMock = jest.fn();
jest.mock('../../../context/ChatContext', () => ({ useChat: () => useChatMock() }));
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi', setLanguage: () => {}, isLoaded: true }),
}));

const chat = (quota: object | null) => ({ language: 'vi', sendMessage: jest.fn(), isStreaming: false, quota });

describe('GuestDemo — hàng chip trên ô nhập', () => {
  it('khách: không còn hộp "Sign in", chỉ 3 chip demo (bỏ chip nón/áo)', () => {
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: null, remaining: null, resetAt: null, locked: false }));
    render(<GuestDemo />);
    expect(screen.queryByRole('button', { name: 'Đăng nhập' })).not.toBeInTheDocument();
    expect(screen.getAllByRole('button').length).toBe(3);
    expect(screen.queryByTestId('accessory-chip-aoTuThan')).not.toBeInTheDocument();
  });

  it('thành viên: không có hàng chip nào', () => {
    useChatMock.mockReturnValue(chat({ mode: 'member_trial', limit: 5, remaining: 5, resetAt: null, locked: false }));
    const { container } = render(<GuestDemo />);
    expect(container).toBeEmptyDOMElement();
  });
});
