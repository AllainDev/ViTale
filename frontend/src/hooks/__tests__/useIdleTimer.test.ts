import { renderHook, act } from '@testing-library/react';
import { useIdleTimer } from '../useIdleTimer';

describe('useIdleTimer', () => {
  beforeEach(() => {
    jest.useFakeTimers();
  });
  afterEach(() => {
    jest.useRealTimers();
  });

  it('starts with isIdle=false and flips to true after timeoutMs with no activity', () => {
    const { result } = renderHook(() => useIdleTimer(1000));

    // Ngay sau mount: isIdle=false (timer đang đếm ngược).
    expect(result.current.isIdle).toBe(false);

    // Advance vừa đủ để vượt timeout: isIdle=true.
    act(() => {
      jest.advanceTimersByTime(1500);
    });
    expect(result.current.isIdle).toBe(true);
  });

  it('does NOT flip to idle before timeoutMs elapses', () => {
    const { result } = renderHook(() => useIdleTimer(1000));
    act(() => {
      jest.advanceTimersByTime(999);
    });
    expect(result.current.isIdle).toBe(false);
  });

  it('resets timer when an activity event fires on document', () => {
    const { result } = renderHook(() => useIdleTimer(1000));

    // Đến 800ms — vẫn chưa idle.
    act(() => {
      jest.advanceTimersByTime(800);
    });
    expect(result.current.isIdle).toBe(false);

    // Giả lập pointermove → timer reset về 0.
    act(() => {
      document.dispatchEvent(new Event('pointermove', { bubbles: true }));
      jest.advanceTimersByTime(800); // chỉ 800ms sau activity → chưa idle.
    });
    expect(result.current.isIdle).toBe(false);

    // Đẩy thêm 250ms (tổng 1050ms sau activity) → idle.
    act(() => {
      jest.advanceTimersByTime(250);
    });
    expect(result.current.isIdle).toBe(true);
  });

  it('reset() can be called externally to force a non-idle state immediately', () => {
    const { result } = renderHook(() => useIdleTimer(1000));

    // Đợi idle.
    act(() => {
      jest.advanceTimersByTime(1500);
    });
    expect(result.current.isIdle).toBe(true);

    // Gọi reset → tắt idle + restart countdown.
    act(() => {
      result.current.reset();
    });
    expect(result.current.isIdle).toBe(false);

    // Sau 999ms vẫn chưa idle.
    act(() => {
      jest.advanceTimersByTime(999);
    });
    expect(result.current.isIdle).toBe(false);

    // Sau thêm 1ms nữa → idle.
    act(() => {
      jest.advanceTimersByTime(2);
    });
    expect(result.current.isIdle).toBe(true);
  });

  it('removes document listeners and clears timer on unmount (no leaks)', () => {
    const removeSpy = jest.spyOn(document, 'removeEventListener');

    const { unmount } = renderHook(() => useIdleTimer(1000));

    // Capture listener count before unmount.
    const callsBefore = removeSpy.mock.calls.length;
    unmount();

    // Cleanup gỡ 9 listeners ACTIVITY_EVENTS (mousemove, pointermove, pointerdown,
    // touchstart, click, wheel, keydown, focusin) + 1 riêng (cùng capture handler).
    // Đếm số event-removal calls trong cleanup.
    const removedTypes = removeSpy.mock.calls
      .slice(callsBefore)
      .filter(([type]) =>
        ['mousemove', 'pointermove', 'pointerdown', 'touchstart', 'click', 'wheel', 'keydown', 'focusin']
          .includes(type as string),
      );
    expect(removedTypes.length).toBeGreaterThanOrEqual(8);

    // Sau unmount, advance timer — không có listener → không trigger; isIdle
    // giữ nguyên state cuối, không leak side-effect nào.
    act(() => {
      jest.advanceTimersByTime(5000);
    });

    removeSpy.mockRestore();
  });

  it('reflects new timeoutMs after prop change without re-registering listeners', () => {
    const { result, rerender } = renderHook(({ ms }: { ms: number }) => useIdleTimer(ms), {
      initialProps: { ms: 1000 },
    });

    act(() => {
      jest.advanceTimersByTime(900);
    });
    expect(result.current.isIdle).toBe(false);

    // Tăng timeout lên 3000 — timer đang chạy KHÔNG tự re-arm; nếu timeout cũ
    // đã đến, idle = true. Còn lại giữ theo timer cũ cho tới khi activity/reset.
    rerender({ ms: 3000 });

    // 200ms sau rerender: tổng 1100ms vượt timeout cũ (1000) → idle = true.
    // (Test xác nhận hook không auto-reset khi prop đổi; chỉ reset mới dùng timeoutMs mới.)
    act(() => {
      jest.advanceTimersByTime(200);
    });
    expect(result.current.isIdle).toBe(true);

    // Gọi reset → timer mới lấy timeoutMs mới (3000ms).
    act(() => {
      result.current.reset();
    });
    expect(result.current.isIdle).toBe(false);

    // 2000ms sau reset → chưa idle (vẫn dưới 3000ms).
    act(() => {
      jest.advanceTimersByTime(2000);
    });
    expect(result.current.isIdle).toBe(false);

    // Đẩy thêm 1100ms → tổng 3100ms vượt 3000ms → idle = true.
    act(() => {
      jest.advanceTimersByTime(1100);
    });
    expect(result.current.isIdle).toBe(true);
  });
});
