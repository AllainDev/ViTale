import '@testing-library/jest-dom'

// jsdom không có IntersectionObserver — StickyAskBar và các component dùng nó sẽ crash trong test.
if (typeof globalThis.IntersectionObserver === 'undefined') {
  class MockIntersectionObserver {
    observe() {}
    unobserve() {}
    disconnect() {}
    takeRecords() { return []; }
    root = null;
    rootMargin = '';
    thresholds = [];
  }
  globalThis.IntersectionObserver = MockIntersectionObserver;
}
