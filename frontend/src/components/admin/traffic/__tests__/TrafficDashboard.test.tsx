import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import '@testing-library/jest-dom';
import type { ReactElement } from 'react';
import { cloneElement } from 'react';
import TrafficDashboard from '../TrafficDashboard';
import { adminTrafficApi, type TrafficResponse, type TrafficSeries } from '../../../../lib/adminTraffic';

// jsdom không đo kích thước ⇒ ResponsiveContainer cho biểu đồ con một khung cố định.
jest.mock('recharts', () => {
  const actual = jest.requireActual('recharts');
  return {
    ...actual,
    ResponsiveContainer: ({ children }: { children: ReactElement<{ width?: number; height?: number }> }) =>
      <div style={{ width: 800, height: 240 }}>{cloneElement(children, { width: 800, height: 240 })}</div>,
  };
});
jest.mock('../../../../lib/adminTraffic', () => ({
  ...jest.requireActual('../../../../lib/adminTraffic'),
  adminTrafficApi: { get: jest.fn() },
}));

const api = adminTrafficApi as jest.Mocked<typeof adminTrafficApi>;
const H = ['2025-03-01T00:00:00', '2025-03-01T01:00:00'];
const series = (keys: string[], rows: number[][]): TrafficSeries => ({
  keys, points: H.map((at, i) => ({ at, values: Object.fromEntries(keys.map((k, j) => [k, rows[i][j]])) })),
});

function fixture(zero = false): TrafficResponse {
  const z = (n: number) => (zero ? 0 : n);
  return {
    from: '2025-03-01T00:00:00', to: '2025-03-02T00:00:00', bucket: 'hour',
    totals: { visitors: z(370), pageViews: z(1252), chatQuestions: z(311), chatters: z(100), newAccounts: z(12) },
    previous: { visitors: z(313), pageViews: z(1000), chatQuestions: z(220), chatters: z(80), newAccounts: z(12) },
    visitors: series(['visitors'], [[z(200)], [z(170)]]),
    pageViews: series(['views'], [[z(700)], [z(552)]]),
    pages: series(['/', '/discover', 'other'], [[z(300), z(100), z(10)], [z(190), z(125), z(5)]]),
    newVsReturning: series(['new', 'returning'], [[z(120), z(80)], [z(93), z(66)]]),
    devices: series(['mobile', 'desktop', 'tablet'], [[z(400), z(200), z(20)], [z(372), z(245), z(18)]]),
    os: series(['ios', 'android'], [[z(1), z(2)], [z(3), z(4)]]),
    browsers: series(['chrome', 'zalo'], [[z(1), z(2)], [z(3), z(4)]]),
    countries: series(['VN', 'unknown'], [[z(1), z(2)], [z(3), z(4)]]),
    chatByTier: series(['guest', 'member', 'premium'], [[z(100), z(60), z(20)], [z(51), z(61), z(19)]]),
    chatters: series(['chatters'], [[z(60)], [z(40)]]),
    limitHits: series(['guest', 'member'], [[z(20), z(5)], [z(15), z(4)]]),
    newAccounts: series(['accounts'], [[z(7)], [z(5)]]),
    tokensByDay: [{ date: '2025-03-01', tokens: z(250000) }],
    dailyTokenBudget: 4000000,
    rankings: {
      pages: [{ key: '/', count: z(490) }, { key: '/discover', count: z(225) }],
      countries: [{ key: 'VN', count: z(626) }],
      screens: [{ key: '390x844', count: z(410) }],
      browsers: [], os: [],
    },
  };
}

const tile = (label: string) => screen.getByText(label, { selector: 'p' }).closest('div')!;

beforeEach(() => { jest.resetAllMocks(); });

it('hiện 5 KPI với giá trị từ dữ liệu và % so kỳ trước', async () => {
  api.get.mockResolvedValue(fixture());
  render(<TrafficDashboard />);
  expect(await screen.findByText('Người dùng duy nhất', { selector: 'p' })).toBeInTheDocument();
  expect(api.get).toHaveBeenCalledWith(expect.objectContaining({ range: '24h' }));
  expect(within(tile('Người dùng duy nhất')).getByText('370')).toBeInTheDocument();
  expect(within(tile('Người dùng duy nhất')).getByText('↗ 18%')).toBeInTheDocument();
  expect(within(tile('Lượt xem trang')).getByText('1.252')).toBeInTheDocument();
  expect(within(tile('Câu chat')).getByText('311')).toBeInTheDocument();
  expect(within(tile('TB câu / người chat')).getByText('3,1')).toBeInTheDocument();
  expect(within(tile('Tài khoản mới')).getByText('12')).toBeInTheDocument();
});

it('biểu đồ "Câu chat theo giờ" có chú thích "Khách" kèm tổng', async () => {
  api.get.mockResolvedValue(fixture());
  render(<TrafficDashboard />);
  const card = (await screen.findByRole('heading', { name: 'Câu chat theo giờ' })).closest('section')!;
  const guest = within(card).getByText('Khách').closest('li')!;
  expect(guest).toHaveTextContent('151');
  expect(card.querySelectorAll('.recharts-bar-rectangle').length).toBeGreaterThan(0);
  expect(screen.getByRole('heading', { name: /Ngân sách: 4\.000\.000 \/ ngày/ })).toBeInTheDocument();
});

it('bấm "7 ngày" ⇒ tải lại với range 7d', async () => {
  api.get.mockResolvedValue(fixture());
  render(<TrafficDashboard />);
  await screen.findByRole('heading', { name: 'Câu chat theo giờ' });
  await act(async () => { fireEvent.click(screen.getByRole('button', { name: '7 ngày' })); });
  expect(api.get).toHaveBeenLastCalledWith(expect.objectContaining({ range: '7d' }));
});

it('dữ liệu toàn 0 ⇒ KPI hiện 0 và —, không ném', async () => {
  api.get.mockResolvedValue(fixture(true));
  render(<TrafficDashboard />);
  await screen.findByText('Người dùng duy nhất', { selector: 'p' });
  expect(within(tile('Người dùng duy nhất')).getByText('0')).toBeInTheDocument();
  expect(within(tile('Người dùng duy nhất')).getByText('—')).toBeInTheDocument();
  expect(within(tile('TB câu / người chat')).getAllByText('—').length).toBeGreaterThan(0);
});

it('lỗi API ⇒ hiện thông báo lỗi', async () => {
  api.get.mockRejectedValue(new Error('boom'));
  render(<TrafficDashboard />);
  expect(await screen.findByRole('alert')).toBeInTheDocument();
});

// Ca nặng nhất file (2 lần tải + lọc): cho 20 s, mặc định 5 s fail giả khi verify chạy song song.
it('chọn một trang ⇒ danh sách lọc vẫn giữ các trang khác từ dữ liệu chưa lọc', async () => {
  api.get.mockImplementation(async (q) => {
    const d = fixture();
    if (q.path) d.rankings.pages = d.rankings.pages.filter(r => r.key === q.path);
    return d;
  });
  render(<TrafficDashboard />);
  await screen.findByText('Người dùng duy nhất', { selector: 'p' });
  const select = screen.getByLabelText('Lọc trang');
  expect(within(select).getAllByRole('option').length).toBe(3);
  fireEvent.change(select, { target: { value: '/discover' } });
  await waitFor(() => expect(api.get).toHaveBeenLastCalledWith(expect.objectContaining({ path: '/discover' })));
  await act(async () => {});
  expect(api.get).toHaveBeenLastCalledWith(expect.objectContaining({ path: '/discover' }));
  const opts = within(screen.getByLabelText('Lọc trang')).getAllByRole('option').map(o => (o as HTMLOptionElement).value);
  expect(opts).toEqual(expect.arrayContaining(['', '/', '/discover']));
}, 20_000);
