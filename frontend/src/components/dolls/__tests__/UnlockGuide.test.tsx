/**
 * V3-14 — UnlockGuide: 4 bước chữ thật, câu QR đúng thực tế (thẻ câu chuyện, không phải váy),
 * nút "Quét mã ngay" ⇒ đăng nhập trước khi chưa đăng nhập, bấm bước ⇒ bước đó đang chọn.
 */
import { fireEvent, render, screen } from '@testing-library/react';
import UnlockGuide from '../UnlockGuide';
import { en } from '../../../lib/locales/en';
import { vi } from '../../../lib/locales/vi';

describe('UnlockGuide', () => {
  it('4 bước + câu QR trên thẻ câu chuyện + hình có aria-label', () => {
    render(<UnlockGuide t={en} language="en" />);
    for (const s of en.unlockGuide.steps) expect(screen.getByRole('button', { name: new RegExp(s) })).toBeInTheDocument();
    expect(screen.getByText('The QR code is on the story card inside the gift box.')).toBeInTheDocument();
    expect(screen.getByRole('img', { name: en.unlockGuide.aria })).toBeInTheDocument();
  });

  it('chưa đăng nhập ⇒ "Quét mã ngay" đi qua đăng nhập, giữ ý định quét', () => {
    render(<UnlockGuide t={vi} language="vi" />);
    const a = screen.getByRole('link', { name: /Quét mã ngay/ });
    expect(a.getAttribute('href')).toBe(`/vi/login?returnTo=${encodeURIComponent('/vi?scan=1')}`);
    expect(screen.getByText('Mã QR nằm trên thẻ câu chuyện trong hộp quà.')).toBeInTheDocument();
  });

  it('bấm bước 3 ⇒ bước 3 là bước hiện tại', () => {
    render(<UnlockGuide t={en} language="en" />);
    const step3 = screen.getByRole('button', { name: /Scan the QR code on the card/ });
    fireEvent.click(step3);
    expect(step3).toHaveAttribute('aria-current', 'step');
  });
});
