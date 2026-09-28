/**
 * P05 — DollCard:
 * - "Price on request" khi price = null
 * - click gọi onOpen
 * - Ctrl+click không chặn (browser mở tab mới)
 */
import { fireEvent, render, screen } from '@testing-library/react';
import DollCard from '../DollCard';
import { FALLBACK_NANG_TAM_DETAIL, FALLBACK_NANG_TAM_SUMMARY } from '../dollsFallback';
import { en } from '../../../lib/locales/en';
import type { Language } from '../../../lib/i18n';

const dollWithPrice: typeof FALLBACK_NANG_TAM_SUMMARY = {
  ...FALLBACK_NANG_TAM_SUMMARY,
  price: '850000',
};
const dollNoPrice: typeof FALLBACK_NANG_TAM_SUMMARY = {
  ...FALLBACK_NANG_TAM_SUMMARY,
  price: null,
};

describe('DollCard', () => {
  it('hiển thị "Price on request" khi price = null', () => {
    render(
      <DollCard
        doll={dollNoPrice}
        t={en}
        language={'en' as Language}
        onOpen={() => {}}
      />,
    );
    expect(screen.getByTestId('product-price')).toHaveTextContent(en.dolls.priceOnRequest);
  });

  it('format price bằng displayVnd khi price có giá trị', () => {
    render(
      <DollCard
        doll={dollWithPrice}
        t={en}
        language={'en' as Language}
        onOpen={() => {}}
      />,
    );
    const priceText = screen.getByTestId('product-price').textContent ?? '';
    expect(priceText).not.toBe('');
    expect(priceText).not.toBe(en.dolls.priceOnRequest);
  });

  it('click gọi onOpen với slug', () => {
    const onOpen = jest.fn();
    render(
      <DollCard
        doll={dollWithPrice}
        t={en}
        language={'en' as Language}
        onOpen={onOpen}
      />,
    );
    fireEvent.click(screen.getByTestId('product-card').querySelector('a')!);
    expect(onOpen).toHaveBeenCalledTimes(1);
  });

  it('Ctrl+click KHÔNG chặn default (browser mở tab mới)', () => {
    const onOpen = jest.fn();
    render(
      <DollCard
        doll={dollWithPrice}
        t={en}
        language={'en' as Language}
        onOpen={onOpen}
      />,
    );
    const link = screen.getByTestId('product-card').querySelector('a')!;
    fireEvent.click(link, { ctrlKey: true });
    expect(onOpen).not.toHaveBeenCalled();
    expect(link.getAttribute('href')).toContain('doll=nang-tam');
  });

  it('hiển thị tên doll ở data-testid="product-title"', () => {
    render(
      <DollCard
        doll={FALLBACK_NANG_TAM_SUMMARY}
        t={en}
        language={'en' as Language}
        onOpen={() => {}}
      />,
    );
    expect(screen.getByTestId('product-title')).toHaveTextContent(FALLBACK_NANG_TAM_DETAIL.name);
  });
});