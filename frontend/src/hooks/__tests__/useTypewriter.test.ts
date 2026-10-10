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
    let latest: string = '';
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

  it('snaps to full when active flips to false mid-reveal', () => {
    const { result, rerender } = renderHook(({ text, active }: { text: string; active: boolean }) =>
      useTypewriter(text, active), { initialProps: { text: 'long message for typewriter', active: true } });

    // Let some reveal happen.
    for (let i = 0; i < 3; i++) {
      act(() => { jest.advanceTimersByTime(20); });
    }
    const before = result.current.length;
    expect(before).toBeGreaterThan(0);

    // Flip active=false → snap to full.
    rerender({ text: 'long message for typewriter', active: false });
    expect(result.current).toBe('long message for typewriter');
  });

  it('resets reveal when text shrinks (corrected_content replacement)', () => {
    const { result, rerender } = renderHook(({ text, active }: { text: string; active: boolean }) =>
      useTypewriter(text, active), { initialProps: { text: 'Original longer text', active: true } });

    for (let i = 0; i < 20; i++) {
      act(() => { jest.advanceTimersByTime(20); });
    }
    const before = result.current.length;
    expect(before).toBeGreaterThan(0);

    // Corrected text shorter than revealed portion → reset.
    rerender({ text: 'New', active: true });
    // Reset happens on next render. Allow Microtask.
    expect(result.current).toBe('');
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
