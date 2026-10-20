import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import '@testing-library/jest-dom';
import PaymentActionDialog from '../PaymentActionDialog';
import { AdminApiError } from '../../../../lib/adminApi';
import { adminPaymentsApi, formatMinor, type AdminPaymentEvent, type AdminPaymentOrder } from '../../../../lib/adminPayments';

// jest không resolve @/ trong jest.mock — dùng đường dẫn tương đối.
jest.mock('../../../../lib/adminPayments', () => ({
  ...jest.requireActual('../../../../lib/adminPayments'),
  adminPaymentsApi: { grant: jest.fn(), assign: jest.fn(), refundQuote: jest.fn(), refunded: jest.fn(), resolve: jest.fn() },
}));

const api = adminPaymentsApi as jest.Mocked<typeof adminPaymentsApi>;
const order: AdminPaymentOrder = {
  code: 'VTLABCDEFGH', provider: 'paypal', status: 'paid', currency: 'USD', amountMinor: 499, paidAmountMinor: 499,
  email: 'khach@example.com', createdAt: '2026-10-01T00:00:00Z', paidAt: '2026-10-01T00:05:00Z', refundedAt: null,
  premiumUntil: '2026-10-31T00:05:00Z', managerNote: null, premiumActive: true,
};
const event: AdminPaymentEvent = {
  id: 'e1', provider: 'sepay', providerEventId: '123456', eventType: 'transfer_in', outcome: 'unmatched',
  amountMinor: 100000, currency: 'VND', content: 'CK sai ma', orderCode: null, receivedAt: '2026-10-02T00:00:00Z',
};
const note = () => screen.getByLabelText(/Ghi chú/);
const confirm = () => screen.getByRole('button', { name: 'Xác nhận' });

beforeEach(() => jest.resetAllMocks());

it('formatMinor: USD theo cent, VND tách riêng', () => {
  expect(formatMinor(499, 'USD')).toBe('4.99 USD');
  expect(formatMinor(100000, 'VND')).toBe('100.000 đ');
});

it('hoàn tiền trong 14 ngày: hiện số đề xuất, thu hồi mặc định bật, ghi chú bắt buộc', async () => {
  api.refundQuote.mockResolvedValue({ daysUsed: 3, amountMinor: 449, currency: 'USD', within14Days: true });
  api.refunded.mockResolvedValue(undefined);
  const onDone = jest.fn();
  render(<PaymentActionDialog action={{ kind: 'refund', order }} onClose={jest.fn()} onDone={onDone} />);

  expect(await screen.findByText('4.49 USD')).toBeInTheDocument();
  expect(screen.getByRole('checkbox', { name: /Thu hồi Premium/ })).toBeChecked();
  expect(confirm()).toBeDisabled();
  fireEvent.change(note(), { target: { value: '  Khách đổi ý  ' } });
  fireEvent.click(confirm());

  await waitFor(() => expect(api.refunded).toHaveBeenCalledWith('VTLABCDEFGH', 'Khách đổi ý', true));
  expect(onDone).toHaveBeenCalledWith(expect.stringContaining('thu hồi Premium'));
});

it('hoàn tiền quá 14 ngày: ô thu hồi mặc định tắt', async () => {
  api.refundQuote.mockResolvedValue({ daysUsed: 15, amountMinor: 249, currency: 'USD', within14Days: false });
  render(<PaymentActionDialog action={{ kind: 'refund', order }} onClose={jest.fn()} onDone={jest.fn()} />);
  await screen.findByText(/Đã quá 14 ngày/);
  expect(screen.getByRole('checkbox', { name: /Thu hồi Premium/ })).not.toBeChecked();
});

it('đơn đã hoàn qua PayPal (FINDINGS V4-015): chỉ thu hồi, ô thu hồi bật và khoá kể cả quá 14 ngày', async () => {
  api.refundQuote.mockResolvedValue({ daysUsed: 15, amountMinor: 249, currency: 'USD', within14Days: false });
  api.refunded.mockResolvedValue(undefined);
  const onDone = jest.fn();
  render(<PaymentActionDialog action={{ kind: 'refund', order: { ...order, status: 'refunded' } }} onClose={jest.fn()} onDone={onDone} />);

  expect(screen.getByRole('heading', { name: 'Thu hồi Premium' })).toBeInTheDocument();
  await screen.findByText(/Đã quá 14 ngày/);
  const box = screen.getByRole('checkbox', { name: /Thu hồi Premium/ });
  expect(box).toBeChecked();
  expect(box).toBeDisabled();
  fireEvent.change(note(), { target: { value: 'PayPal đã hoàn' } });
  fireEvent.click(confirm());

  await waitFor(() => expect(api.refunded).toHaveBeenCalledWith('VTLABCDEFGH', 'PayPal đã hoàn', true));
  expect(onDone).toHaveBeenCalledWith('Đã thu hồi Premium của đơn VTLABCDEFGH.');
});

it('gán theo email: chỉ gửi email (không gửi code), cần nhập đích', async () => {
  api.assign.mockResolvedValue({ code: 'VTLNEWCODE2', status: 'paid' });
  const onDone = jest.fn();
  render(<PaymentActionDialog action={{ kind: 'assign', event }} onClose={jest.fn()} onDone={onDone} />);

  fireEvent.click(screen.getByRole('radio', { name: /Email tài khoản/ }));
  fireEvent.change(note(), { target: { value: 'Khách ghi sai mã' } });
  expect(confirm()).toBeDisabled();
  fireEvent.change(screen.getByRole('textbox', { name: 'Email tài khoản' }), { target: { value: 'khach@example.com' } });
  fireEvent.click(confirm());

  await waitFor(() => expect(api.assign).toHaveBeenCalledWith('e1', { email: 'khach@example.com', note: 'Khách ghi sai mã' }));
  expect(onDone).toHaveBeenCalledWith(expect.stringContaining('VTLNEWCODE2'));
});

it('lỗi từ máy chủ: hiện câu tiếng Việt, giữ hộp thoại để thử lại', async () => {
  api.grant.mockRejectedValue(new AdminApiError(409, 'PAYMENT_INVALID_STATE', 'x'));
  const onDone = jest.fn();
  render(<PaymentActionDialog action={{ kind: 'grant', order: { ...order, status: 'pending' } }} onClose={jest.fn()} onDone={onDone} />);

  fireEvent.change(note(), { target: { value: 'Khách gửi biên lai CK' } });
  fireEvent.click(confirm());

  expect(await screen.findByRole('alert')).toHaveTextContent('không ở trạng thái cho phép');
  expect(onDone).not.toHaveBeenCalled();
  expect(confirm()).toBeEnabled();
});
