/**
 * P04 — useDollRoute hook:
 * - Mount: hydrate slug từ URL
 * - openDoll(slug): pushState thêm ?doll=<slug>, cập nhật state
 * - closeDoll: nếu có entry trước thì history.back; ngược lại replaceState xoá doll
 * - popstate: đồng bộ state với URL
 */
import { act, renderHook } from '@testing-library/react';
import { useDollRoute } from '../useDollRoute';

// jsdom không implement window.scrollTo / matchMedia — useDollRoute gọi cả hai.
// Mock ở đây (chỉ file test này) để không ảnh hưởng test khác.
beforeAll(() => {
  if (!window.scrollTo) {
    window.scrollTo = () => {};
  }
  if (!window.matchMedia) {
    window.matchMedia = () => ({
      matches: false,
      media: '',
      onchange: null,
      addEventListener: () => {},
      removeEventListener: () => {},
      addListener: () => {},
      removeListener: () => {},
      dispatchEvent: () => false,
    });
  }
});

// jsdom cung cấp history + location; đảm bảo clean giữa các test
afterEach(() => {
  window.history.replaceState({}, '', '/');
});

function setUrl(search: string) {
  window.history.replaceState({}, '', search ? `/?${search}` : '/');
}

describe('useDollRoute', () => {
  it('ban đầu slug = null khi URL không có ?doll=', () => {
    setUrl('');
    const { result } = renderHook(() => useDollRoute());
    expect(result.current.slug).toBeNull();
  });

  it('hydrate slug từ URL khi mount', () => {
    setUrl('doll=nang-tam');
    const { result } = renderHook(() => useDollRoute());
    expect(result.current.slug).toBe('nang-tam');
  });

  it('openDoll(slug) → pushState thêm ?doll= và set slug', () => {
    setUrl('');
    const { result } = renderHook(() => useDollRoute());

    act(() => result.current.openDoll('nang-tam'));

    expect(result.current.slug).toBe('nang-tam');
    expect(window.location.search).toContain('doll=nang-tam');
  });

  it('closeDoll xoá ?doll= khỏi URL (history.length === 1 → replaceState)', () => {
    // Khi history.length <= 1 (vd vào thẳng ?doll=… không qua pushState trước đó) → replaceState.
    // Mock history.length = 1 để buộc nhánh replaceState (jsdom history.length có thể >= 1 sau mount).
    Object.defineProperty(window.history, 'length', { configurable: true, value: 1 });

    setUrl('doll=nang-tam');
    const { result } = renderHook(() => useDollRoute());
    expect(result.current.slug).toBe('nang-tam');

    act(() => result.current.closeDoll());

    expect(result.current.slug).toBeNull();
    expect(window.location.search).not.toContain('doll=');
  });

  it('popstate đồng bộ state với URL', () => {
    setUrl('doll=nang-tam');
    const { result } = renderHook(() => useDollRoute());
    expect(result.current.slug).toBe('nang-tam');

    act(() => {
      setUrl('');
      window.dispatchEvent(new PopStateEvent('popstate'));
    });

    expect(result.current.slug).toBeNull();
  });
});