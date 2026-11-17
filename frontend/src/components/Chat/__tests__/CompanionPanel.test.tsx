import { render, screen, fireEvent } from '@testing-library/react';
import '@testing-library/jest-dom';
import { CompanionPanel } from '../CompanionPanel';

const useChatMock = jest.fn(() => ({
  messages: [],
  isStreaming: false,
  language: 'vi',
  sessionId: null,
  sendMessage: jest.fn(),
  sessions: [],
  refreshSessions: jest.fn(),
  loadSession: jest.fn(() => false),
  removeSessionById: jest.fn(),
  startNewChat: jest.fn(),
  quota: { mode: 'member_trial', limit: 5, remaining: 5, resetAt: null, locked: false },
  refreshQuota: jest.fn(),
}));

jest.mock('../../../context/ChatContext', () => ({
  useChat: () => useChatMock(),
}));

jest.mock('../../../context/ThemeContext', () => ({
  useTheme: () => ({ theme: 'light', toggleTheme: jest.fn() }),
}));
jest.mock('../../../context/AuthContext', () => ({
  useAuth: () => ({ user: { id: 't1', email: 'a@b.c', isRegistered: true, hasPassword: true } }),
}));

jest.mock('../AnimatedBackground', () => ({
  AnimatedBackground: () => <div data-testid="animated-background" />,
}));

jest.mock('../AvatarStage', () => ({
  AvatarStage: () => <div data-testid="avatar-stage" />,
}));

jest.mock('react-markdown', () => ({
  __esModule: true,
  default: ({ children }: { children: string }) => <div data-testid="markdown">{children}</div>,
}));

beforeAll(() => {
  (window as unknown as { SpeechRecognition: unknown }).SpeechRecognition = class {
    start() {}
    stop() {}
    abort() {}
    lang: string = 'vi-VN';
    continuous: boolean = false;
    interimResults: boolean = false;
    onresult: ((event: unknown) => void) | null = null;
    onend: (() => void) | null = null;
    onerror: ((event: unknown) => void) | null = null;
  };
});

describe('CompanionPanel', () => {
  beforeEach(() => {
    useChatMock.mockReturnValue({
      messages: [],
      isStreaming: false,
      language: 'vi',
      sessionId: null,
      sendMessage: jest.fn(),
      sessions: [],
      refreshSessions: jest.fn(),
      loadSession: jest.fn(() => false),
      removeSessionById: jest.fn(),
      startNewChat: jest.fn(),
      quota: { mode: 'member_trial', limit: 5, remaining: 5, resetAt: null, locked: false },
      refreshQuota: jest.fn(),
    });
  });

  it('renders all main sections', () => {
    render(<CompanionPanel />);
    expect(screen.getByTestId('companion-panel')).toBeInTheDocument();
    expect(screen.getByTestId('animated-background')).toBeInTheDocument();
    expect(screen.getByTestId('avatar-stage')).toBeInTheDocument();
    expect(screen.getByTestId('hamburger-button')).toBeInTheDocument();
    expect(screen.getByTestId('theme-toggle')).toBeInTheDocument();
    expect(screen.getByTestId('welcome-bubble')).toHaveTextContent(/Xin chào! Mình là Nàng Tấm/i);
    expect(screen.getByPlaceholderText(/Hỏi Nàng Tấm về Hà Nội/i)).toBeInTheDocument();
    // Bỏ cột nút mic / chụp / chia sẻ bên phải.
    expect(screen.queryByTestId('camera-button')).not.toBeInTheDocument();
    expect(screen.queryByTestId('share-button')).not.toBeInTheDocument();
  });

  it('calls sendMessage when input + Enter', () => {
    const sendMessage = jest.fn();
    useChatMock.mockReturnValue({
      messages: [],
      isStreaming: false,
      language: 'vi',
      sessionId: null,
      sendMessage,
      sessions: [],
      refreshSessions: jest.fn(),
      loadSession: jest.fn(() => false),
      removeSessionById: jest.fn(),
      startNewChat: jest.fn(),
      quota: { mode: 'member_trial', limit: 5, remaining: 5, resetAt: null, locked: false },
      refreshQuota: jest.fn(),
    });
    render(<CompanionPanel />);
    const input = screen.getByPlaceholderText(/Hỏi Nàng Tấm/i);
    fireEvent.change(input, { target: { value: 'Test message' } });
    fireEvent.keyDown(input, { key: 'Enter', code: 'Enter' });
    expect(sendMessage).toHaveBeenCalledWith('Test message');
  });

  it('opens history drawer when hamburger clicked', () => {
    render(<CompanionPanel />);
    // Initially drawer should be closed (translated off-screen)
    expect(screen.getByRole('dialog', { name: /lịch sử/i })).toHaveClass('-translate-x-full');
    fireEvent.click(screen.getByTestId('hamburger-button'));
    // After click, drawer should slide in (translate-x-0)
    expect(screen.getByRole('dialog', { name: /lịch sử/i })).toHaveClass('translate-x-0');
  });

  it('điện thoại: đóng bàn phím (rời ô nhập) ⇒ trang lệch được đưa về đầu; còn gõ thì không', () => {
    jest.useFakeTimers();
    const scrollTo = jest.fn();
    const origScrollTo = window.scrollTo;
    window.scrollTo = scrollTo as unknown as typeof window.scrollTo;
    Object.defineProperty(window, 'scrollY', { configurable: true, value: 180 });
    try {
      const { unmount } = render(<CompanionPanel />);
      expect(document.documentElement).toHaveClass('chat-screen');
      const input = screen.getByPlaceholderText(/Hỏi Nàng Tấm/i);
      input.focus();
      fireEvent.focusOut(screen.getByTestId('hamburger-button')); // focusout khác, ô nhập vẫn đang gõ
      jest.advanceTimersByTime(300);
      expect(scrollTo).not.toHaveBeenCalled();
      input.blur();
      jest.advanceTimersByTime(300);
      expect(scrollTo).toHaveBeenCalledWith(0, 0);
      unmount();
      expect(document.documentElement).not.toHaveClass('chat-screen');
    } finally {
      window.scrollTo = origScrollTo;
      Object.defineProperty(window, 'scrollY', { configurable: true, value: 0 });
      jest.useRealTimers();
    }
  });
});