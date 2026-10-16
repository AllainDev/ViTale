import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import '@testing-library/jest-dom';
import AuthScreen from '../auth/AuthScreen';
import type { BrandTheme } from '../../types';

jest.mock('next/navigation', () => ({ useRouter: () => ({ push: jest.fn() }) }));
jest.mock('../../context/AuthContext', () => ({ useAuth: () => ({ refreshProfile: jest.fn() }) }));
jest.mock('../../context/LanguageContext', () => ({ useLanguage: () => ({ language: 'vi' }) }));
jest.mock('../auth/GoogleLoginButton', () => ({ __esModule: true, default: () => null }));
jest.mock('../auth/FacebookLoginButton', () => ({ __esModule: true, default: () => null }));

const theme = { primaryColor: '#000', secondaryColor: '#111' } as BrandTheme;
const json = (status: number, body: unknown) =>
  Promise.resolve({ ok: status < 400, status, json: () => Promise.resolve(body) } as Response);

const fetchMock = jest.fn();
beforeEach(() => {
  fetchMock.mockReset();
  global.fetch = fetchMock as unknown as typeof fetch;
});

const submitLogin = (container: HTMLElement) => {
  fireEvent.change(container.querySelector('#auth-email')!, { target: { value: 'a@b.vn' } });
  fireEvent.change(container.querySelector('#auth-password')!, { target: { value: 'whatever' } });
  fireEvent.submit(container.querySelector('form')!);
};

describe('AuthScreen (V4-03)', () => {
  it('chưa xác minh email ⇒ hiện câu tiếng Việt + nút gửi lại; bấm ⇒ gọi resend-verification', async () => {
    fetchMock.mockReturnValueOnce(json(401, { errorCode: 'AUTH_EMAIL_NOT_VERIFIED', message: 'Please verify your email before logging in' }));
    const { container } = render(<AuthScreen brandTheme={theme} setActiveScreen={jest.fn()} />);

    submitLogin(container);

    expect(await screen.findByText('Bạn cần xác minh email trước. Có thể gửi lại link xác minh.')).toBeInTheDocument();
    fetchMock.mockReturnValueOnce(json(200, { success: true }));
    fireEvent.click(screen.getByRole('button', { name: 'Gửi lại email xác minh' }));

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2));
    const [url, init] = fetchMock.mock.calls[1];
    expect(String(url)).toMatch(/\/auth\/resend-verification$/);
    expect(JSON.parse(init.body)).toEqual({ email: 'a@b.vn' });
    expect(await screen.findByText('Nếu email có tài khoản, chúng tôi đã gửi link mới.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Gửi lại email xác minh' })).toBeDisabled();
  });

  it('lỗi validate của server ⇒ trang vi không hiện chuỗi tiếng Anh thô', async () => {
    fetchMock.mockReturnValueOnce(json(400, { errorCode: 'VALIDATION_ERROR', details: { fields: { email: ['Invalid email format'] } } }));
    const { container } = render(<AuthScreen brandTheme={theme} setActiveScreen={jest.fn()} />);

    submitLogin(container);

    expect(await screen.findByText('Email không hợp lệ (không nhận email tạm thời).')).toBeInTheDocument();
    expect(container.textContent).not.toContain('Invalid');
  });

  it('đăng ký: mật khẩu yếu ⇒ hiện điều kiện còn thiếu và khoá nút Đăng ký', () => {
    const { container } = render(<AuthScreen brandTheme={theme} setActiveScreen={jest.fn()} />);
    fireEvent.click(screen.getAllByRole('button', { name: 'Đăng ký' })[0]);

    fireEvent.change(container.querySelector('#auth-password')!, { target: { value: 'short' } });

    expect(screen.getByText('Ít nhất 10 ký tự')).toBeInTheDocument();
    expect(container.querySelector('button[type="submit"]')).toBeDisabled();
    expect(fetchMock).not.toHaveBeenCalled();
  });
});
