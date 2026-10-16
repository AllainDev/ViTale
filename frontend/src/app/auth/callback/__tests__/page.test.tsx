import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import AuthCallbackPage from '../page';

const push = jest.fn();
let mockParams = new URLSearchParams();

jest.mock('next/navigation', () => ({
  useRouter: () => ({ push }),
  useSearchParams: () => mockParams,
}));
jest.mock('../../../../context/AuthContext', () => ({ useAuth: () => ({ refreshProfile: jest.fn(() => Promise.resolve()) }) }));
jest.mock('../../../../context/LanguageContext', () => ({ useLanguage: () => ({ language: 'vi' }) }));

beforeEach(() => push.mockReset());

describe('/auth/callback', () => {
  it('error=email_required ⇒ hiện đúng câu, không tự chuyển về trang chủ', () => {
    mockParams = new URLSearchParams('error=email_required');
    render(<AuthCallbackPage />);

    expect(screen.getByText(
      'Tài khoản Facebook của bạn không chia sẻ email. Hãy cho phép chia sẻ email, hoặc đăng nhập bằng Google / email.',
    )).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Trở về trang đăng nhập/ })).toHaveAttribute('href', '/vi/login');
    expect(push).not.toHaveBeenCalled();
  });

  it('mã lạ ⇒ câu chung', () => {
    mockParams = new URLSearchParams('error=weird');
    render(<AuthCallbackPage />);

    expect(screen.getByText('Đăng nhập bằng Google/Facebook không thành công. Vui lòng thử lại.')).toBeInTheDocument();
    expect(push).not.toHaveBeenCalled();
  });
});
