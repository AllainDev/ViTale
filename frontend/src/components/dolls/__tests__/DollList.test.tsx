/**
 * P05 — DollList:
 * - 1 Doll: KHÔNG render grid, có "More dolls…"
 * - 2 Doll trở lên: có grid + featured doll
 */
import { render, screen } from '@testing-library/react';
import DollList from '../DollList';
import { FALLBACK_NANG_TAM_SUMMARY } from '../dollsFallback';
import { en } from '../../../lib/locales/en';
import type { Language } from '../../../lib/i18n';
import type { DollSummary } from '../types';

function makeDoll(overrides: Partial<DollSummary> = {}): DollSummary {
  return {
    id: overrides.id ?? `id-${Math.random()}`,
    slug: overrides.slug ?? 'a-doll',
    title: overrides.title ?? 'Doll A',
    vietnameseTitle: overrides.vietnameseTitle ?? 'Búp bê A',
    price: overrides.price ?? null,
    region: overrides.region ?? 'Hà Nội',
    material: overrides.material ?? null,
    image: overrides.image ?? '/a.webp',
    secondaryImage: overrides.secondaryImage ?? null,
    subtitleEn: overrides.subtitleEn ?? null,
    subtitleVi: overrides.subtitleVi ?? null,
    stampText: overrides.stampText ?? null,
    productType: 'Doll',
    isHighlight: overrides.isHighlight ?? false,
  };
}

describe('DollList', () => {
  it('1 Doll: KHÔNG có grid, có thông báo "More dolls…"', () => {
    render(
      <DollList
        dolls={[FALLBACK_NANG_TAM_SUMMARY]}
        t={en}
        language={'en' as Language}
        onOpen={() => {}}
        onAsk={() => {}}
      />,
    );
    expect(screen.queryByRole('region', { name: en.dolls.title })).not.toBeInTheDocument();
    expect(screen.getByText(en.dolls.moreComing)).toBeInTheDocument();
  });

  it('2 Doll trở lên: có grid với DollCard (Featured + Grid)', () => {
    const a = makeDoll({ id: 'a', slug: 'a', isHighlight: true });
    const b = makeDoll({ id: 'b', slug: 'b', region: 'Hội An' });
    render(
      <DollList
        dolls={[a, b]}
        t={en}
        language={'en' as Language}
        onOpen={() => {}}
        onAsk={() => {}}
      />,
    );
    // 1 featured (cũng có data-testid="product-card") + 1 grid item = 2 cards.
    expect(screen.getAllByTestId('product-card').length).toBe(2);
  });

  it('hiển thị chip lọc vùng khi ≥2 vùng', () => {
    const a = makeDoll({ id: 'a', region: 'Hà Nội' });
    const b = makeDoll({ id: 'b', region: 'Hội An' });
    render(
      <DollList
        dolls={[a, b]}
        t={en}
        language={'en' as Language}
        onOpen={() => {}}
        onAsk={() => {}}
      />,
    );
    expect(screen.getByRole('group', { name: en.dolls.filterAll })).toBeInTheDocument();
  });
});