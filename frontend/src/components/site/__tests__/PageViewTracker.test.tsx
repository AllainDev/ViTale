import { render } from '@testing-library/react';
import PageViewTracker from '../PageViewTracker';

let mockPath = '/vi';
jest.mock('next/navigation', () => ({ usePathname: () => mockPath }));

describe('PageViewTracker', () => {
  let beacon: jest.Mock;
  beforeEach(() => {
    beacon = jest.fn(() => true);
    Object.defineProperty(navigator, 'sendBeacon', { value: beacon, configurable: true });
  });

  it('sends one page_view per path change', () => {
    mockPath = '/vi';
    const { rerender } = render(<PageViewTracker />);
    mockPath = '/vi/discover';
    rerender(<PageViewTracker />);
    expect(beacon).toHaveBeenCalledTimes(2);
  });

  it('counts landing on / once (redirect to /vi does not double count)', () => {
    mockPath = '/';
    const { rerender } = render(<PageViewTracker />);
    mockPath = '/vi';
    rerender(<PageViewTracker />);
    expect(beacon).toHaveBeenCalledTimes(1);
  });

  it('skips admin', () => {
    mockPath = '/admin/dashboard';
    render(<PageViewTracker />);
    expect(beacon).not.toHaveBeenCalled();
  });
});
