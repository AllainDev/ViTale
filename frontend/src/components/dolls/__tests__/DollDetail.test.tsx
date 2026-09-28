/**
 * P06 — DollDetail:
 * - Ẩn section "Her story" khi storyEn & storyVi đều rỗng.
 * - Ẩn section "What she wears" khi outfit rỗng.
 * - Ẩn section "In the box" khi accessories rỗng.
 * - "Ask about this doll" gọi onAsk.
 * - document.title = "<tên> — ViTale" và khôi phục khi unmount.
 */
import { fireEvent, render, screen } from '@testing-library/react';
import DollDetail from '../DollDetail';
import { FALLBACK_NANG_TAM_DETAIL } from '../dollsFallback';
import { en } from '../../../lib/locales/en';
import type { Language } from '../../../lib/i18n';

describe('DollDetail', () => {
  it('Ẩn "Her story" khi story rỗng', () => {
    const doll = {
      ...FALLBACK_NANG_TAM_DETAIL,
      storyEn: null,
      storyVi: null,
    };
    render(
      <DollDetail
        doll={doll}
        t={en}
        language={'en' as Language}
        onBack={() => {}}
        onAsk={() => {}}
      />,
    );
    expect(screen.queryByRole('heading', { name: en.dolls.herStory })).not.toBeInTheDocument();
  });

  it('Ẩn "What she wears" khi outfit rỗng', () => {
    const doll = {
      ...FALLBACK_NANG_TAM_DETAIL,
      outfitEn: [],
      outfitVi: [],
    };
    render(
      <DollDetail
        doll={doll}
        t={en}
        language={'en' as Language}
        onBack={() => {}}
        onAsk={() => {}}
      />,
    );
    expect(screen.queryByRole('heading', { name: en.dolls.whatSheWears })).not.toBeInTheDocument();
  });

  it('Ẩn "In the box" khi accessories rỗng', () => {
    const doll = {
      ...FALLBACK_NANG_TAM_DETAIL,
      accessories: [],
    };
    render(
      <DollDetail
        doll={doll}
        t={en}
        language={'en' as Language}
        onBack={() => {}}
        onAsk={() => {}}
      />,
    );
    expect(screen.queryByRole('heading', { name: en.dolls.inTheBox })).not.toBeInTheDocument();
  });

  it('"Ask about this doll" gọi onAsk', () => {
    const onAsk = jest.fn();
    render(
      <DollDetail
        doll={FALLBACK_NANG_TAM_DETAIL}
        t={en}
        language={'en' as Language}
        onBack={() => {}}
        onAsk={onAsk}
      />,
    );
    fireEvent.click(screen.getAllByRole('button', { name: en.dolls.askAboutDoll })[0]!);
    expect(onAsk).toHaveBeenCalled();
  });

  it('cập nhật document.title = "<tên> — ViTale"', () => {
    const prevTitle = document.title;
    render(
      <DollDetail
        doll={FALLBACK_NANG_TAM_DETAIL}
        t={en}
        language={'en' as Language}
        onBack={() => {}}
        onAsk={() => {}}
      />,
    );
    expect(document.title).toBe(`${FALLBACK_NANG_TAM_DETAIL.name} — ViTale`);
    // Khôi phục khi unmount
    document.title = prevTitle;
  });
});