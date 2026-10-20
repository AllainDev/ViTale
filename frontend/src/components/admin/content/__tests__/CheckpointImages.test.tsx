import { fireEvent, render, screen } from '@testing-library/react';
import { CheckpointImages } from '../CheckpointImages';

// Jest không có alias '@/' ⇒ mock ảo hai module component dùng.
jest.mock('@/lib/adminCheckpoints', () => ({ adminCheckpoints: {} }), { virtual: true });
jest.mock('@/lib/adminApi', () => ({ adminErrorText: String }), { virtual: true });

test('chưa chọn file ⇒ nút "Chọn ảnh…" bấm được và mở hộp chọn; chọn xong ⇒ "Tải lên"', () => {
  render(<CheckpointImages checkpointId="c1" images={[]} onChange={() => {}} />);
  const input = screen.getByLabelText('Chọn ảnh') as HTMLInputElement;
  const click = jest.spyOn(input, 'click');
  const btn = screen.getByRole('button', { name: /Chọn ảnh…/ });
  expect(btn).toBeEnabled();
  fireEvent.click(btn);
  expect(click).toHaveBeenCalled();

  fireEvent.change(input, { target: { files: [new File(['x'], 'a.jpg', { type: 'image/jpeg' })] } });
  expect(screen.getByRole('button', { name: /Tải lên/ })).toBeEnabled();
});
