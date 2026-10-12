import { render, screen, fireEvent } from '@testing-library/react';
import '@testing-library/jest-dom';
import { GuestDemo } from '../GuestDemo';

const useChatMock = jest.fn();
jest.mock('../../../context/ChatContext', () => ({ useChat: () => useChatMock() }));
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi', setLanguage: () => {}, isLoaded: true }),
}));

const askAboutAccessory = jest.fn();
const chat = (quota: object | null) => ({ language: 'vi', sendMessage: jest.fn(), isStreaming: false, quota, askAboutAccessory });

describe('GuestDemo — hàng chip trên ô nhập', () => {
  it('khách: không còn hộp "Sign in", có chip demo + chip phụ kiện', () => {
    useChatMock.mockReturnValue(chat({ mode: 'guest_demo', limit: null, remaining: null, resetAt: null, locked: false }));
    render(<GuestDemo />);
    expect(screen.queryByRole('button', { name: 'Đăng nhập' })).not.toBeInTheDocument();
    expect(screen.getAllByRole('button').length).toBe(5);
  });

  it('thành viên: chỉ còn 2 chip phụ kiện; bấm ⇒ hỏi về phụ kiện đó', () => {
    useChatMock.mockReturnValue(chat({ mode: 'member_trial', limit: 5, remaining: 5, resetAt: null, locked: false }));
    render(<GuestDemo />);
    expect(screen.getAllByRole('button').length).toBe(2);
    fireEvent.click(screen.getByTestId('accessory-chip-aoTuThan'));
    expect(askAboutAccessory).toHaveBeenCalledWith('aoTuThan');
  });
});
