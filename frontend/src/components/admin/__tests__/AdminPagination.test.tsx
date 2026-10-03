/** V29: AdminPagination — total 356, pageSize 20, page 5 ⇒ text "Hiển thị 81–100 / 356"; bấm Cuối/Trang. */
import { render, screen, fireEvent } from '@testing-library/react';
import '@testing-library/jest-dom';
import { AdminPagination } from '../AdminPagination';

describe('AdminPagination', () => {
  it('hiển thị text showing khi total > 0', () => {
    render(<AdminPagination page={5} pageSize={20} total={356} onChange={() => {}} />);
    expect(screen.getByText('Hiển thị 81–100 / 356')).toBeInTheDocument();
  });

  it('không render khi total = 0', () => {
    const { container } = render(<AdminPagination page={1} pageSize={20} total={0} onChange={() => {}} />);
    expect(container.firstChild).toBeNull();
  });

  it('bấm "Trang cuối" gọi onChange(18, 20)', () => {
    const onChange = jest.fn();
    render(<AdminPagination page={5} pageSize={20} total={356} onChange={onChange} />);
    fireEvent.click(screen.getByLabelText('Trang cuối'));
    expect(onChange).toHaveBeenCalledWith(18, 20);
  });

  it('bấm "Trang đầu" gọi onChange(1, 20)', () => {
    const onChange = jest.fn();
    render(<AdminPagination page={5} pageSize={20} total={356} onChange={onChange} />);
    fireEvent.click(screen.getByLabelText('Trang đầu'));
    expect(onChange).toHaveBeenCalledWith(1, 20);
  });

  it('đổi số dòng gọi onChange(1, 50) (về trang 1)', () => {
    const onChange = jest.fn();
    render(<AdminPagination page={5} pageSize={20} total={356} onChange={onChange} />);
    fireEvent.change(screen.getByLabelText('Số dòng'), { target: { value: '50' } });
    expect(onChange).toHaveBeenCalledWith(1, 50);
  });

  it('Trang đầu + Trang trước disabled khi page=1', () => {
    render(<AdminPagination page={1} pageSize={20} total={356} onChange={() => {}} />);
    expect(screen.getByLabelText('Trang đầu')).toBeDisabled();
    expect(screen.getByLabelText('Trang trước')).toBeDisabled();
  });

  it('Trang sau + Trang cuối disabled ở trang cuối', () => {
    render(<AdminPagination page={18} pageSize={20} total={356} onChange={() => {}} />);
    expect(screen.getByLabelText('Trang sau')).toBeDisabled();
    expect(screen.getByLabelText('Trang cuối')).toBeDisabled();
  });

  it('nút trang hiện tại có aria-current=page', () => {
    render(<AdminPagination page={5} pageSize={20} total={356} onChange={() => {}} />);
    expect(screen.getByLabelText('Trang 5')).toHaveAttribute('aria-current', 'page');
  });
});