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
});
