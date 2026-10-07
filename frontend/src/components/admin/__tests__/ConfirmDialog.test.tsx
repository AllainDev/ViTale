import { fireEvent, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import ConfirmDialog from '../ConfirmDialog';

describe('ConfirmDialog', () => {
  const baseProps = { open: true, title: 'Xác nhận', message: 'Bạn chắc chứ?', onCancel: jest.fn(), onConfirm: jest.fn() };

  it('không có điều kiện ⇒ bấm nút Xác nhận gọi onConfirm với lý do rỗng', () => {
    const onConfirm = jest.fn();
    render(<ConfirmDialog {...baseProps} onConfirm={onConfirm} confirmLabel="Xoá" />);
    fireEvent.click(screen.getByRole('button', { name: 'Xoá' }));
    expect(onConfirm).toHaveBeenCalledWith('');
  });

  it('requireReason ⇒ nút Xác nhận disabled tới khi nhập lý do', () => {
    const onConfirm = jest.fn();
    render(<ConfirmDialog {...baseProps} reasonLabel="Lý do *" requireReason onConfirm={onConfirm} />);
    const btn = screen.getByRole('button', { name: 'Xác nhận' });
    expect(btn).toBeDisabled();
    fireEvent.change(screen.getByLabelText('Lý do *', { exact: false }), { target: { value: 'abuse' } });
    expect(btn).not.toBeDisabled();
    fireEvent.click(btn);
    expect(onConfirm).toHaveBeenCalledWith('abuse');
  });

  it('requireText ⇒ chỉ enable khi nhập đúng chuỗi xác nhận', () => {
    render(<ConfirmDialog {...baseProps} requireText="XOA VINH VIEN" />);
    const btn = screen.getByRole('button', { name: 'Xác nhận' });
    expect(btn).toBeDisabled();
    fireEvent.change(screen.getByLabelText(/XOA VINH VIEN/), { target: { value: 'xoa vinh vien' } });
    expect(btn).toBeDisabled();
    fireEvent.change(screen.getByLabelText(/XOA VINH VIEN/), { target: { value: 'XOA VINH VIEN' } });
    expect(btn).not.toBeDisabled();
  });

  it('Esc đóng', () => {
    const onCancel = jest.fn();
    render(<ConfirmDialog {...baseProps} onCancel={onCancel} />);
    fireEvent.keyDown(window, { key: 'Escape' });
    expect(onCancel).toHaveBeenCalled();
  });

  it('focus mặc định vào nút Huỷ', () => {
    render(<ConfirmDialog {...baseProps} />);
    expect(screen.getByRole('button', { name: 'Huỷ' })).toHaveFocus();
  });
});