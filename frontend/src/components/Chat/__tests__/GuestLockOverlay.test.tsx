import { act, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';

let mockChat: Record<string, unknown> = {};
let mockBusy = false;
const listeners = new Set<() => void>();
jest.mock('../../../context/ChatContext', () => ({ useChat: () => mockChat }));
jest.mock('../../../context/LanguageContext', () => ({ useLanguage: () => ({ language: 'vi' }) }));
jest.mock('../../../lib/tts', () => ({
  isSpeechBusy: () => mockBusy,
  subscribeSpeech: (l: () => void) => { listeners.add(l); return () => listeners.delete(l); },
}));
jest.mock('../QuotaExhaustedModal', () => ({ QuotaExhaustedModal: () => <div role="dialog">Quét mã QR</div> }));

import { GuestLockOverlay, LOCK_DELAY_MS } from '../GuestLockOverlay';

const locked = { mode: 'member_trial', locked: true, remaining: 0, limit: 3, used: 3, resetAt: 'r1' };
const setBusy = (v: boolean) => { mockBusy = v; act(() => listeners.forEach((l) => l())); };

beforeEach(() => { jest.useFakeTimers(); mockBusy = false; });
afterEach(() => jest.useRealTimers());

it('câu 3/3: không che khi chữ còn chạy / giọng còn đọc; chỉ hiện sau khi đọc xong + chờ thêm', () => {
  mockChat = { quota: locked, isStreaming: true };
  const onOpenChange = jest.fn();
  const { rerender } = render(<GuestLockOverlay onOpenChange={onOpenChange} />);
  act(() => { jest.advanceTimersByTime(LOCK_DELAY_MS * 2); });
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();

  mockBusy = true;
  mockChat = { ...mockChat, isStreaming: false };
  rerender(<GuestLockOverlay onOpenChange={onOpenChange} />);
  act(() => { jest.advanceTimersByTime(LOCK_DELAY_MS * 2); });
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();

  setBusy(false);
  act(() => { jest.advanceTimersByTime(LOCK_DELAY_MS - 100); });
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  expect(onOpenChange).toHaveBeenLastCalledWith(false);
  act(() => { jest.advanceTimersByTime(200); });
  expect(screen.getByRole('dialog')).toBeInTheDocument();
  // Modal mở ⇒ báo CompanionPanel tạm dừng vẽ 3D.
  expect(onOpenChange).toHaveBeenLastCalledWith(true);
});

it('khách chưa đăng nhập (guest_demo) không mở modal', () => {
  mockChat = { quota: { ...locked, mode: 'guest_demo' }, isStreaming: false };
  render(<GuestLockOverlay />);
  act(() => { jest.advanceTimersByTime(LOCK_DELAY_MS * 2); });
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
});
