import { act, render, screen } from '@testing-library/react';
import { BrandLoader } from '../BrandLoader';
import { dict } from '../../../lib/i18n';

const t = dict.en.pageMeta;

describe('BrandLoader (V3-15)', () => {
  beforeEach(() => jest.useFakeTimers());
  afterEach(() => jest.useRealTimers());

  it('đổi câu văn hoá mỗi 4 s và mời thử lại sau 20 s', () => {
    const onRetry = jest.fn();
    render(<BrandLoader onRetry={onRetry} />);
    expect(screen.getByText(t.loadingFacts[0])).toBeInTheDocument();
    act(() => { jest.advanceTimersByTime(4000); });
    expect(screen.getByText(t.loadingFacts[1])).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: t.retry })).toBeNull();
    act(() => { jest.advanceTimersByTime(16000); });
    screen.getByRole('button', { name: t.retry }).click();
    expect(onRetry).toHaveBeenCalled();
  });

  it('hiện % khi có tiến độ thật', () => {
    render(<BrandLoader progress={42.4} />);
    expect(screen.getByText('42% loaded')).toBeInTheDocument();
  });
});
