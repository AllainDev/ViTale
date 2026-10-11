import { render, act } from '@testing-library/react';
import QRScanner from '../QRScanner';

const instances: { start: jest.Mock; stop: jest.Mock; clear: jest.Mock; isScanning: boolean; resolveStart: () => void }[] = [];
jest.mock('html5-qrcode', () => ({
  Html5Qrcode: jest.fn().mockImplementation(() => {
    let resolveStart = () => {};
    const inst = {
      isScanning: false,
      start: jest.fn(() => new Promise<void>((r) => { resolveStart = () => { inst.isScanning = true; r(); }; })),
      stop: jest.fn(async () => { inst.isScanning = false; }),
      clear: jest.fn(),
      get resolveStart() { return resolveStart; },
    };
    instances.push(inst);
    return inst;
  }),
}));
jest.mock('../../context/LanguageContext', () => ({ useLanguage: () => ({ language: 'vi' }) }));

beforeEach(() => { instances.length = 0; });

it('đóng máy quét khi camera còn đang khởi động ⇒ vẫn tắt camera', async () => {
  const { unmount } = render(<QRScanner onScanSuccess={jest.fn()} onClose={jest.fn()} />);
  unmount();
  await act(async () => { instances.forEach((i) => i.resolveStart()); });
  expect(instances.length).toBeGreaterThan(0);
  instances.forEach((i) => expect(i.stop).toHaveBeenCalled());
});

it('render lại với callback mới không mở thêm camera', () => {
  const { rerender } = render(<QRScanner onScanSuccess={jest.fn()} onClose={jest.fn()} />);
  const n = instances.length;
  rerender(<QRScanner onScanSuccess={jest.fn()} onClose={jest.fn()} />);
  expect(instances.length).toBe(n);
});
