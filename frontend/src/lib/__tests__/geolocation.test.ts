/** V18: getBestPosition — accuracy tốt nhất trong timeout, fallback khi cần, clearWatch luôn chạy. */
import { getBestPosition, type GeoFix } from '../geolocation';

type Pos = { coords: { latitude: number; longitude: number; accuracy: number }; timestamp: number };
type Err = { code: 1 | 2 | 3; message: string };

let mockWatchSuccess: ((pos: Pos) => void) | null = null;
let mockWatchError: ((err: Err) => void) | null = null;
let mockWatchOpts: unknown = null;
let mockWatchId = 0;
let mockCurrentSuccess: ((pos: Pos) => void) | null = null;
let mockCurrentError: ((err: Err) => void) | null = null;

const mockGeo = {
  watchPosition(success: (pos: Pos) => void, error: (err: Err) => void, opts: unknown) {
    mockWatchSuccess = success;
    mockWatchError = error;
    mockWatchOpts = opts;
    mockWatchId += 1;
    return mockWatchId;
  },
  clearWatch(id: number) {
    if (id === mockWatchId) {
      mockWatchSuccess = null;
      mockWatchError = null;
    }
  },
  getCurrentPosition(success: (pos: Pos) => void, error: (err: Err) => void) {
    mockCurrentSuccess = success;
    mockCurrentError = error;
  },
};

beforeEach(() => {
  // jsdom có navigator.geolocation sẵn — thay thế bằng mock qua defineProperty.
  Object.defineProperty(globalThis, 'navigator', {
    value: { geolocation: mockGeo },
    writable: true,
    configurable: true,
  });
  mockWatchSuccess = null;
  mockWatchError = null;
  mockWatchOpts = null;
  mockCurrentSuccess = null;
  mockCurrentError = null;
  jest.useFakeTimers();
});

afterEach(() => {
  jest.useRealTimers();
});

function makeFix(accuracy: number): Pos {
  return { coords: { latitude: 21.0285, longitude: 105.8542, accuracy }, timestamp: Date.now() };
}

/** Bắt đầu getBestPosition, đợi watchLocation chạy xong (Promise đầu tiên resolve). */
async function start(): Promise<void> {
  const p = getBestPosition({ timeoutMs: 1000, targetAccuracy: 30 });
  // Đợi microtask để getBestPosition đăng ký watchPosition.
  await Promise.resolve();
  // Gọi success với watchSuccess hiện tại (đã được set).
  (p as unknown); // tránh unused
}

describe('getBestPosition', () => {
  it('trả về fix có accuracy ≤ target ngay khi đạt', async () => {
    const p = getBestPosition({ timeoutMs: 5000, targetAccuracy: 30 });
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(80));
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(45));
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(20));
    const r = await p;
    expect(r.ok).toBe(true);
    if (r.ok) expect(r.fix.accuracy).toBe(20);
  });

  it('hết giờ thì trả fix tốt nhất đã có', async () => {
    const p = getBestPosition({ timeoutMs: 1000, targetAccuracy: 30 });
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(80));
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(60));
    jest.advanceTimersByTime(1000);
    const r = await p;
    expect(r.ok).toBe(true);
    if (r.ok) expect(r.fix.accuracy).toBe(60);
  });

  it('error code 1 ⇒ denied, không fallback', async () => {
    const p = getBestPosition({ timeoutMs: 1000 });
    await Promise.resolve();
    mockWatchError?.({ code: 1, message: 'denied' });
    const r = await p;
    expect(r.ok).toBe(false);
    if (!r.ok) expect(r.code).toBe('denied');
    expect(mockCurrentSuccess).toBeNull();
  });

  it('không có fix + timeout ⇒ fallback getCurrentPosition', async () => {
    const p = getBestPosition({ timeoutMs: 500 });
    jest.advanceTimersByTime(500);
    mockCurrentSuccess?.(makeFix(150));
    const r = await p;
    expect(r.ok).toBe(true);
    if (r.ok) expect(r.fix.accuracy).toBe(150);
  });

  it('luôn clearWatch khi kết thúc', async () => {
    const p = getBestPosition({ timeoutMs: 1000 });
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(20));
    await p;
    expect(mockWatchSuccess).toBeNull();
  });

  it('không có navigator.geolocation ⇒ unsupported', async () => {
    (globalThis as unknown as { navigator: unknown }).navigator = {};
    const r = await getBestPosition();
    expect(r.ok).toBe(false);
    if (!r.ok) expect(r.code).toBe('unsupported');
  });

  it('onProgress được gọi mỗi lần có fix mới', async () => {
    const progress: number[] = [];
    const p = getBestPosition({ timeoutMs: 1000, targetAccuracy: 30, onProgress: (fix: GeoFix) => progress.push(fix.accuracy) });
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(80));
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(60));
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(20));
    await p;
    expect(progress).toEqual([80, 60, 20]);
  });

  it('watchPosition được gọi với maximumAge:0', async () => {
    const p = getBestPosition({ timeoutMs: 1000 });
    await Promise.resolve();
    mockWatchSuccess?.(makeFix(20));
    await p;
    expect(mockWatchOpts).toMatchObject({ enableHighAccuracy: true, maximumAge: 0 });
  });
});

describe('start helper', () => {
  it('đăng ký watchPosition', async () => {
    await start();
    expect(mockWatchSuccess).not.toBeNull();
  });
});