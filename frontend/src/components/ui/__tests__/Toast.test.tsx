/** V23: Toast — glass-strong, aria-live=polite, tự ẩn sau 4s. */
import { render, screen, fireEvent, act } from '@testing-library/react';
import '@testing-library/jest-dom';
import { Toast } from '../Toast';

describe('Toast', () => {
  beforeEach(() => jest.useFakeTimers());
  afterEach(() => jest.useRealTimers());

  it('không render khi message=null', () => {
    const { container } = render(<Toast message={null} onDismiss={() => {}} />);
    expect(container.firstChild).toBeNull();
  });

  it('hiện message với role=status + aria-live=polite', () => {
    render(<Toast message="Đã lưu" onDismiss={() => {}} />);
    const box = screen.getByRole('status');
    expect(box).toHaveAttribute('aria-live', 'polite');
    expect(box).toHaveTextContent('Đã lưu');
  });

  it('tự ẩn sau 4 s (mặc định)', () => {
    const onDismiss = jest.fn();
    render(<Toast message="OK" onDismiss={onDismiss} />);
    expect(onDismiss).not.toHaveBeenCalled();
    act(() => { jest.advanceTimersByTime(4000); });
    expect(onDismiss).toHaveBeenCalledTimes(1);
  });

  it('tự ẩn theo timeoutMs tuỳ chỉnh', () => {
    const onDismiss = jest.fn();
    render(<Toast message="Xong" onDismiss={onDismiss} timeoutMs={2000} />);
    act(() => { jest.advanceTimersByTime(1999); });
    expect(onDismiss).not.toHaveBeenCalled();
    act(() => { jest.advanceTimersByTime(1); });
    expect(onDismiss).toHaveBeenCalledTimes(1);
  });

  it('timeoutMs=0 thì KHÔNG tự ẩn', () => {
    const onDismiss = jest.fn();
    render(<Toast message="Pin" onDismiss={onDismiss} timeoutMs={0} />);
    act(() => { jest.advanceTimersByTime(10000); });
    expect(onDismiss).not.toHaveBeenCalled();
  });

  it('nút đóng gọi onDismiss', () => {
    const onDismiss = jest.fn();
    render(<Toast message="Đóng" onDismiss={onDismiss} />);
    fireEvent.click(screen.getByLabelText('Đóng thông báo'));
    expect(onDismiss).toHaveBeenCalledTimes(1);
  });
});