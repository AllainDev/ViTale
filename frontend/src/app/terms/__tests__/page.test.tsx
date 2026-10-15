import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import Terms from '../page';
import Privacy from '../../privacy/page';
import { en } from '../../../lib/locales/en';
import { vi } from '../../../lib/locales/vi';

let mockLang: 'en' | 'vi' = 'en';
jest.mock('next/navigation', () => ({ useRouter: () => ({ push: jest.fn() }) }));
jest.mock('../../../context/LanguageContext', () => ({ useLanguage: () => ({ language: mockLang, setLanguage: jest.fn() }) }));

describe('V4-21: điều khoản Premium & thanh toán', () => {
  it('EN: mục "Premium & payments" có neo #premium, 14 days, câu đồng ý nguyên văn', () => {
    mockLang = 'en';
    const { container } = render(<Terms />);
    expect(screen.getByRole('heading', { name: 'Premium & payments' })).toHaveAttribute('id', 'premium');
    expect(container).toHaveTextContent('14 days');
    expect(container).toHaveTextContent(en.premium.consent);
    expect(container).toHaveTextContent('Last updated: 15/10/2026');
  });

  it('VI: mục "Premium & thanh toán" có neo #premium, 14 ngày, câu đồng ý nguyên văn', () => {
    mockLang = 'vi';
    const { container } = render(<Terms />);
    expect(screen.getByRole('heading', { name: 'Premium & thanh toán' })).toHaveAttribute('id', 'premium');
    expect(container).toHaveTextContent('14 ngày');
    expect(container).toHaveTextContent(vi.premium.consent);
  });

  it('privacy EN/VI có mục thanh toán, nói rõ không lưu số thẻ', () => {
    mockLang = 'en';
    const { container, unmount } = render(<Privacy />);
    expect(screen.getByRole('heading', { name: 'Payments' })).toBeInTheDocument();
    expect(container).toHaveTextContent('never receives or stores your card number');
    unmount();
    mockLang = 'vi';
    const vn = render(<Privacy />);
    expect(screen.getByRole('heading', { name: 'Thanh toán' })).toBeInTheDocument();
    expect(vn.container).toHaveTextContent('không lưu số thẻ');
  });
});
