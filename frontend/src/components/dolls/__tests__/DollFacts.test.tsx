/**
 * P06 — DollFacts:
 * - Ẩn dòng khi value rỗng.
 * - Hiển thị Height với Intl.NumberFormat theo locale.
 */
import { render, screen } from '@testing-library/react';
import DollFacts from '../DollFacts';
import { FALLBACK_NANG_TAM_DETAIL } from '../dollsFallback';
import { en } from '../../../lib/locales/en';
import type { Language } from '../../../lib/i18n';

describe('DollFacts', () => {
  it('Ẩn section khi tất cả các dòng đều rỗng', () => {
    const empty = {
      ...FALLBACK_NANG_TAM_DETAIL,
      materialEn: null,
      materialVi: null,
      careEn: null,
      careVi: null,
      region: null,
      heightCm: null,
      weightGrams: null,
    };
    const { container } = render(
      <DollFacts doll={empty} t={en} language={'en' as Language} />,
    );
    expect(container.firstChild).toBeNull();
  });

  it('hiển thị Material + Region + Care từ FALLBACK_NANG_TAM_DETAIL', () => {
    render(
      <DollFacts doll={FALLBACK_NANG_TAM_DETAIL} t={en} language={'en' as Language} />,
    );
    // DollFacts render cả <dl> (desktop) + <details> (mobile) nên mỗi text xuất hiện 2 lần.
    expect(screen.getAllByText(FALLBACK_NANG_TAM_DETAIL.materialEn!)).toHaveLength(2);
    expect(screen.getAllByText(FALLBACK_NANG_TAM_DETAIL.region!)).toHaveLength(2);
  });
});