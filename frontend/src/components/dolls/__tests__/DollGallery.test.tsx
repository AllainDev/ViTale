/**
 * P06 — DollGallery:
 * - Phím ←/→ đổi ảnh và cập nhật `aria-current` trên thumbnail.
 */
import { fireEvent, render, screen } from '@testing-library/react';
import DollGallery from '../DollGallery';
import type { DollImage } from '../types';
import type { Language } from '../../../lib/i18n';

function makeImages(): DollImage[] {
  return [
    { url: '/a.webp', altEn: 'A en', altVi: 'A vi', captionEn: 'Cap A', captionVi: 'Mô tả A' },
    { url: '/b.webp', altEn: 'B en', altVi: 'B vi', captionEn: null, captionVi: null },
    { url: '/c.webp', altEn: 'C en', altVi: 'C vi', captionEn: null, captionVi: null },
  ];
}

describe('DollGallery', () => {
  it('render ảnh đầu + thumbnails với aria-current=true trên ảnh 1', () => {
    render(<DollGallery images={makeImages()} language={'en' as Language} />);
    // Caption "Cap A" hiển thị 2 lần: 1 trong <p> caption + 1 trong aria-label của thumbnail.
    expect(screen.getAllByText('Cap A')).toHaveLength(2);
    const thumbs = screen.getAllByRole('button', { name: /Show photo/ });
    expect(thumbs).toHaveLength(3);
    expect(thumbs[0]).toHaveAttribute('aria-current', 'true');
  });

  it('ArrowRight đổi sang ảnh 2', () => {
    render(<DollGallery images={makeImages()} language={'en' as Language} />);
    const thumbs = screen.getAllByRole('button', { name: /Show photo/ });
    fireEvent.keyDown(thumbs[0]!, { key: 'ArrowRight' });
    expect(thumbs[0]).toHaveAttribute('aria-current', 'false');
    expect(thumbs[1]).toHaveAttribute('aria-current', 'true');
  });

  it('ArrowLeft đổi về ảnh trước (cuộn vòng khi ở ảnh đầu)', () => {
    render(<DollGallery images={makeImages()} language={'en' as Language} />);
    const thumbs = screen.getAllByRole('button', { name: /Show photo/ });
    fireEvent.keyDown(thumbs[0]!, { key: 'ArrowLeft' });
    // Vì chỉ có 3 ảnh, ArrowLeft từ 0 → 2 (cuộn vòng).
    expect(thumbs[2]).toHaveAttribute('aria-current', 'true');
  });

  it('click thumbnail chuyển ảnh chính', () => {
    render(<DollGallery images={makeImages()} language={'en' as Language} />);
    const thumbs = screen.getAllByRole('button', { name: /Show photo/ });
    fireEvent.click(thumbs[2]!);
    expect(thumbs[2]).toHaveAttribute('aria-current', 'true');
    expect(thumbs[0]).toHaveAttribute('aria-current', 'false');
  });
});