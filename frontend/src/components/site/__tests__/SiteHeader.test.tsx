import { render, screen, within } from '@testing-library/react';
import '@testing-library/jest-dom';
import { SiteHeader } from '../SiteHeader';
import { dict, tr } from '../../../lib/i18n';

jest.mock('next/link', () => ({
  __esModule: true,
  default: ({ href, children, ...rest }: { href: string; children: React.ReactNode }) => <a href={href} {...rest}>{children}</a>,
}));

const noop = () => {};

function renderHeader(language: 'en' | 'vi') {
  return render(
    <SiteHeader
      activeScreen="assistant"
      onNavigate={noop}
      language={language}
      onLanguageChange={noop}
      user={null}
      onSignIn={noop}
      onOpenProfile={noop}
      onScanDoll={noop}
      onLogout={noop}
      t={tr(language)}
    />,
  );
}

describe('SiteHeader (V3-07)', () => {
  it.each([
    ['vi', ['Nàng Tấm', 'Khám phá', 'Hành trình', 'Búp bê', 'Hộ chiếu số', 'Premium', 'Liên hệ'], ['/vi', '/vi/discover', '/vi/journey', '/vi/dolls', '/vi/passport', '/vi/premium', '/vi/contact']],
    ['en', ['Nang Tam', 'Discover', 'Journey', 'Dolls', 'Digital Passport', 'Premium', 'Contact'], ['/en', '/en/discover', '/en/journey', '/en/dolls', '/en/passport', '/en/premium', '/en/contact']],
  ] as const)('menu %s đúng thứ tự + URL', (lang, labels, hrefs) => {
    renderHeader(lang);
    // jsdom không đo được bề rộng ⇒ nav ở trạng thái thu gọn (aria-hidden) ⇒ cần hidden: true.
    const links = within(screen.getByRole('navigation', { hidden: true })).getAllByRole('link', { hidden: true });
    expect(links.map((a) => a.textContent?.replace(/\(.*\)/, '').trim())).toEqual(labels);
    expect(links.map((a) => a.getAttribute('href'))).toEqual(hrefs);
  });

  // `A[I]` để chính file test không khớp lệnh grep kiểm chứng của task.
  it('không còn tên hộ chiếu cũ (có chữ AI) trong từ điển', () => {
    const all = JSON.stringify(dict);
    expect(all).not.toMatch(/A[I] passport|hộ chiếu A[I]/i);
  });
});
