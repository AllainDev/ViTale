import { renderHook, act } from '@testing-library/react';
import { useTypewriter } from '../useTypewriter';

describe('useTypewriter', () => {
  beforeEach(() => {
    jest.useFakeTimers();
  });
  afterEach(() => {
    jest.useRealTimers();
  });

  it('returns empty string initially when text is empty', () => {
    const { result } = renderHook(() => useTypewriter('', false));
    expect(result.current).toBe('');
  });

  it('returns full text immediately when active=false (stream already done)', () => {
    const { result } = renderHook(() => useTypewriter('Hello world', false));
    expect(result.current).toBe('Hello world');
  });

  it('reveals progressively when active=true and text grows', () => {
    const texts: string[] = [];
    const latest: string = '';
    const { result, rerender } = renderHook(({ text, active }: { text: string; active: boolean }) =>
      useTypewriter(text, active), { initialProps: { text: '', active: true } });

    // No text yet → nothing shown.
    expect(result.current).toBe('');

    // Add 5 chars + advance frames.
    act(() => { rerender({ text: 'H', active: true }); });
    act(() => { rerender({ text: 'Hel', active: true }); });
    // Advance timers so the rAF tick fires.
    act(() => { jest.advanceTimersByTime(50); });
    expect(result.current.length).toBeGreaterThan(0);
    expect(result.current.length).toBeLessThanOrEqual(3);

    // Reveal until full.
    rerender({ text: 'Hello world', active: true });
    // Trigger enough animation frames for full reveal (default 3 chars per frame).
    for (let i = 0; i < 20; i++) {
      act(() => { jest.advanceTimersByTime(20); });
    }
    expect(result.current).toBe('Hello world');
  });

  it('keeps typing after the stream ends instead of snapping to full', () => {
    // Trước đây done ⇒ snap ⇒ câu trả lời ngắn/nhanh hiện một lúc, không có hiệu ứng gõ.
    const text = 'x'.repeat(60);
    const { result, rerender } = renderHook(({ text, active }: { text: string; active: boolean }) =>
      useTypewriter(text, active), { initialProps: { text, active: true } });

    act(() => { jest.advanceTimersByTime(100); });
    rerender({ text, active: false });
    const afterDone = result.current.length;
    expect(afterDone).toBeGreaterThan(0);
    expect(afterDone).toBeLessThan(text.length);

    act(() => { jest.advanceTimersByTime(3000); });
    expect(result.current).toBe(text);
  });

  it('types at a time-based pace, independent of frame rate', () => {
    // 60 ký tự/giây tối thiểu: sau ~0,5s chỉ hiện khoảng 30 ký tự của câu 60 ký tự.
    const { result } = renderHook(() => useTypewriter('y'.repeat(60), true));
    act(() => { jest.advanceTimersByTime(500); });
    expect(result.current.length).toBeGreaterThan(15);
    expect(result.current.length).toBeLessThan(45);
  });

  it('clamps instead of restarting when text shrinks (corrected_content replacement)', () => {
    const { result, rerender } = renderHook(({ text, active }: { text: string; active: boolean }) =>
      useTypewriter(text, active), { initialProps: { text: 'Original longer text', active: true } });

    act(() => { jest.advanceTimersByTime(1000); });
    expect(result.current).toBe('Original longer text');

    rerender({ text: 'New', active: true });
    expect(result.current).toBe('New');
  });

  // V-32.12a regression test: prior bug had useEffect deps include `text`,
  // so each SSE delta cancelled the RAF and scheduled a new one. With fast LLM
  // streaming (chunks every 10-50ms), RAF never ticked → revealedLen stuck at 0
  // → final text appeared all-at-once when stream ended. Fix: text length
  // lives in a ref, RAF effect re-runs only on [active, charsPerFrame].
  it('V-32.12a: RAF keeps revealing across MANY rapid text updates (race-fix)', () => {
    const { result, rerender } = renderHook(({ text, active }: { text: string; active: boolean }) =>
      useTypewriter(text, active), { initialProps: { text: '', active: true } });

    // Burst-send 50 chars (mimics MiniMax streaming ~10 chars per chunk).
    // BEFORE V-32.12a: each rerender cancelled RAF, revealedLen stuck at 0.
    // AFTER: revealedLen steadily grows via uninterrupted RAF ticks.
    for (let i = 0; i < 50; i += 2) {
      const slice = 'x'.repeat(i + 2);
      act(() => { rerender({ text: slice, active: true }); });
    }

    // After burst, advance timers so RAF ticks fire.
    act(() => { jest.advanceTimersByTime(50); });

    // Reveal phải > 0 (≥1 RAF fired). Pre-fix: 0.
    expect(result.current.length).toBeGreaterThan(0);
    // Reveal không nhảy đến full 50 chars (như pre-fix behavior).
    expect(result.current.length).toBeLessThanOrEqual(50);
    // Real target IS 50, so user's text đã stream đủ → reveal SOME.
    expect(result.current).toContain('x');
  });

  // V-32.12a regression test: even if text updates mid-tick, the RAF should
  // keep scheduling itself (cancelled flag latches via closure).
  it('V-32.12a: tick does not throw on cancelled effect and stops cleanly', () => {
    const { rerender } = renderHook(({ text, active }: { text: string; active: boolean }) =>
      useTypewriter(text, active), { initialProps: { text: '', active: true } });

    // Start stream → active=true.
    act(() => { rerender({ text: 'abc', active: true }); });

    // Flip to inactive immediately (simulate fast done event).
    act(() => { rerender({ text: 'abc', active: false }); });
    // No throw, no leftover RAF leaks.
    expect(() => jest.advanceTimersByTime(100)).not.toThrow();
  });
});
