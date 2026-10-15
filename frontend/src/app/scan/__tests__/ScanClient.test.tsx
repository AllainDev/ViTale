import { act, render, screen, waitFor } from '@testing-library/react';
import '@testing-library/jest-dom';
import ScanClient from '../ScanClient';
import { ApiError } from '../../../lib/api';
import { getPendingClaim } from '../../../lib/pendingClaim';

const TOKEN = 'VID-ABCD-EFGH-JKMN';

const mockClaim = jest.fn();
let mockAuth = { isAuthenticated: true, isLoading: false };

jest.mock('../../../lib/api', () => {
  const actual = jest.requireActual('../../../lib/api');
  return { ...actual, dollsApi: { claim: (t: string) => mockClaim(t) } };
});
jest.mock('../../../context/AuthContext', () => ({ useAuth: () => mockAuth }));
jest.mock('../../../context/LanguageContext', () => ({ useLanguage: () => ({ language: 'vi' }) }));
jest.mock('../../../lib/clientLog', () => ({ reportClientError: jest.fn() }));
const assign = jest.fn();
jest.mock('../../../components/dolls/PendingClaimRunner', () => {
  const actual = jest.requireActual('../../../components/dolls/PendingClaimRunner');
  return {
    ...actual,
    navigateTo: (url: string) => assign(url),
    goToAssistant: (id: string) => assign('/vi?unlocked=' + id),
  };
});
jest.mock('../../../components/AppBackground', () => ({ AppBackground: () => null }));
jest.mock('../../../components/site/BrandLoader', () => ({ BrandLoader: () => <div>loading</div> }));
jest.mock('next/image', () => ({
  __esModule: true,
  // eslint-disable-next-line @next/next/no-img-element, jsx-a11y/alt-text -- stub trong test
  default: (props: Record<string, unknown>) => <img {...(props as object)} />,
}));

const replaceState = jest.spyOn(window.history, 'replaceState');

beforeEach(() => {
  // jsdom không cho định nghĩa lại window.location ⇒ đặt URL thật bằng pushState.
  window.history.pushState(null, '', `/scan#t=${TOKEN}`);
  mockClaim.mockReset();
  assign.mockReset();
  replaceState.mockClear();
  localStorage.clear();
  mockAuth = { isAuthenticated: true, isLoading: false };
});

describe('ScanClient', () => {
  it('chưa đăng nhập ⇒ lưu mã chờ và chuyển sang đăng nhập', async () => {
    mockAuth = { isAuthenticated: false, isLoading: false };
    render(<ScanClient />);

    await waitFor(() => expect(assign).toHaveBeenCalledWith('/vi/login?reason=claim'));
    expect(getPendingClaim()).toBe(TOKEN);
    expect(mockClaim).not.toHaveBeenCalled();
    expect(replaceState).toHaveBeenCalledWith(null, '', '/scan');
  });

  it('409 TOKEN_CLAIMED_BY_OTHER ⇒ câu tiếng Việt, xoá mã chờ, không có nút Thử lại', async () => {
    mockClaim.mockRejectedValue(new ApiError(409, 'x', 'TOKEN_CLAIMED_BY_OTHER'));
    render(<ScanClient />);

    expect(await screen.findByText('Mã QR này đã được tài khoản khác sử dụng.')).toBeInTheDocument();
    expect(getPendingClaim()).toBeNull();
    expect(screen.queryByRole('button', { name: 'Thử lại' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Liên hệ ViTale' })).toHaveAttribute('href', '/vi/contact?topic=account');
  });

  it('lỗi mạng ⇒ có nút Thử lại, mã chờ còn', async () => {
    mockClaim.mockRejectedValue(new TypeError('Failed to fetch'));
    render(<ScanClient />);

    expect(await screen.findByText('Không kết nối được. Kiểm tra mạng và thử lại.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeInTheDocument();
    expect(getPendingClaim()).toBe(TOKEN);
  });

  it('mở khoá xong ⇒ hiệu ứng rồi vào Trợ lý 3D', async () => {
    jest.useFakeTimers();
    try {
      mockClaim.mockResolvedValue({
        alreadyOwned: false,
        retroactiveBonusXp: 0,
        doll: { productId: 'p1', slug: 'nang-tam', nameEn: 'Tam', nameVi: 'Nàng Tấm', coverImageUrl: null, claimedAt: '2026-10-03T00:00:00Z', model: null },
      });
      render(<ScanClient />);

      // V4-19: hiệu ứng mới — chữ ở 1,4 s, tự vào Trợ lý sau 5 s.
      expect(await screen.findByTestId('unlock-celebration')).toBeInTheDocument();
      expect(getPendingClaim()).toBeNull();
      act(() => { jest.advanceTimersByTime(1400); });
      expect(screen.getByText('Búp bê của bạn đã được mở khoá')).toBeInTheDocument();
      expect(assign).not.toHaveBeenCalled();
      act(() => { jest.advanceTimersByTime(3600); });
      expect(assign).toHaveBeenCalledWith('/vi?unlocked=p1');
    } finally {
      jest.useRealTimers();
    }
  });
});
