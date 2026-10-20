import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import AdminPaymentsPage from '../page';
import { adminPaymentsApi, type AdminPaymentEvent, type AdminPaymentOrder } from '../../../../lib/adminPayments';

let mockParams = new URLSearchParams();
jest.mock('next/navigation', () => ({ useSearchParams: () => mockParams }));
jest.mock('../../../../lib/adminPayments', () => ({
  ...jest.requireActual('../../../../lib/adminPayments'),
  adminPaymentsApi: { orders: jest.fn(), events: jest.fn() },
}));

const api = adminPaymentsApi as jest.Mocked<typeof adminPaymentsApi>;
const order: AdminPaymentOrder = {
  code: 'VTLABCDEFGH', provider: 'sepay', status: 'paid', currency: 'VND', amountMinor: 100000, paidAmountMinor: 100000,
  email: 'khach@example.com', createdAt: '2026-10-01T00:00:00Z', paidAt: '2026-10-01T00:05:00Z', refundedAt: null,
  premiumUntil: '2026-10-31T00:05:00Z', managerNote: null, premiumActive: true,
};
const event: AdminPaymentEvent = {
  id: 'e1', provider: 'sepay', providerEventId: '123456', eventType: 'transfer_in', outcome: 'unmatched',
  amountMinor: 100000, currency: 'VND', content: 'CK sai ma', orderCode: null, receivedAt: '2026-10-02T00:00:00Z',
};

beforeEach(() => {
  jest.resetAllMocks();
  api.orders.mockResolvedValue({ items: [order], total: 1, page: 1, pageSize: 20 });
  api.events.mockResolvedValue({ items: [event], total: 1, page: 1, pageSize: 20 });
});

it('?code= lọc sẵn đơn; đơn đã trả có nút "Đã hoàn tiền"', async () => {
  mockParams = new URLSearchParams('code=VTLABCDEFGH');
  render(<AdminPaymentsPage />);
  expect(await screen.findByRole('button', { name: 'Đã hoàn tiền' })).toBeInTheDocument();
  expect(api.orders).toHaveBeenCalledWith(expect.objectContaining({ q: 'VTLABCDEFGH', page: 1 }));
  expect(screen.getByLabelText('Tìm đơn')).toHaveValue('VTLABCDEFGH');
  expect(screen.queryByRole('button', { name: 'Kích hoạt tay' })).not.toBeInTheDocument();
});

it('đơn đã hoàn còn Premium có nút "Thu hồi Premium"; hết Premium thì không (FINDINGS V4-015)', async () => {
  mockParams = new URLSearchParams();
  api.orders.mockResolvedValue({ items: [{ ...order, status: 'refunded' }, { ...order, code: 'VTLZZZZZZZZ', status: 'refunded', premiumActive: false }], total: 2, page: 1, pageSize: 20 });
  render(<AdminPaymentsPage />);
  expect(await screen.findAllByRole('button', { name: 'Thu hồi Premium' })).toHaveLength(1);
  expect(screen.queryByRole('button', { name: 'Đã hoàn tiền' })).not.toBeInTheDocument();
});

it('?tab=unmatched mở tab giao dịch chưa khớp (chỉ giao dịch đang mở)', async () => {
  mockParams = new URLSearchParams('tab=unmatched');
  render(<AdminPaymentsPage />);
  expect(await screen.findByRole('button', { name: 'Gán' })).toBeInTheDocument();
  expect(screen.getByRole('tab', { name: 'Giao dịch chưa khớp' })).toHaveAttribute('aria-selected', 'true');
  expect(api.events).toHaveBeenCalledWith('open', 1, 20);
  expect(api.orders).not.toHaveBeenCalled();
});
