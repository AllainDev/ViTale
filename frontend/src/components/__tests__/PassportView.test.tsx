import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import PassportView from '../PassportView';

const mockProvinces = jest.fn();
let mockAuth = { user: null, isAuthenticated: false, isLoading: false };

jest.mock('../../lib/destinationsApi', () => ({
  destinationsApi: { provinces: () => mockProvinces(), province: jest.fn() },
  checkpointSource: () => ({ provinces: () => mockProvinces(), province: jest.fn() }),
}));
jest.mock('../../lib/api', () => ({ gamificationApi: { getStatus: jest.fn().mockResolvedValue(null) } }));
jest.mock('../../context/AuthContext', () => ({ useAuth: () => mockAuth }));
jest.mock('../../context/LanguageContext', () => ({ useLanguage: () => ({ language: 'vi' }) }));
jest.mock('../destinations/DestinationPopup', () => ({ DestinationPopup: () => null }));
jest.mock('next/dynamic', () => () => () => null);
jest.mock('../journey/ui', () => ({ usePrefersReducedMotion: () => true }));
jest.mock('next/navigation', () => ({ useRouter: () => ({ push: jest.fn() }) }));
jest.mock('next/image', () => ({
  __esModule: true,
  // eslint-disable-next-line @next/next/no-img-element, jsx-a11y/alt-text -- stub trong test
  default: (props: Record<string, unknown>) => <img {...(props as object)} />,
}));

describe('PassportView — API tỉnh lỗi', () => {
  beforeEach(() => mockProvinces.mockRejectedValue(new Error('down')));

  it('khách vẫn thấy sổ mẫu + nút đăng nhập', async () => {
    mockAuth = { user: null, isAuthenticated: false, isLoading: false };
    render(<PassportView />);
    expect((await screen.findAllByText('Đăng nhập')).length).toBeGreaterThan(0);
    expect(screen.queryByText('Chưa tải được hộ chiếu.')).not.toBeInTheDocument();
  });

  it('thành viên thấy lỗi + Thử lại', async () => {
    mockAuth = { user: null, isAuthenticated: true, isLoading: false };
    render(<PassportView />);
    expect(await screen.findByText('Chưa tải được hộ chiếu.')).toBeInTheDocument();
  });
});
