import { deltaText, keyLabel, toChartRows } from '../adminTraffic';

describe('deltaText', () => {
  it('tăng / giảm / không đổi / kỳ trước 0', () => {
    expect(deltaText(118, 100)).toBe('↗ 18%');
    expect(deltaText(97, 100)).toBe('↘ 3%');
    expect(deltaText(100, 100)).toBe('0%');
    expect(deltaText(5, 0)).toBe('—');
  });
});

describe('toChartRows', () => {
  it('giữ thứ tự điểm và điền đủ khoá (thiếu ⇒ 0)', () => {
    const rows = toChartRows({
      keys: ['mobile', 'desktop'],
      points: [
        { at: '2025-03-01T01:00:00', values: { mobile: 3, desktop: 1 } },
        { at: '2025-03-01T00:00:00', values: { mobile: 2 } },
      ],
    });
    expect(rows).toEqual([
      { at: '2025-03-01T01:00:00', mobile: 3, desktop: 1 },
      { at: '2025-03-01T00:00:00', mobile: 2, desktop: 0 },
    ]);
  });
});

describe('keyLabel', () => {
  it('nhãn tiếng Việt, mã quốc gia qua Intl, khoá lạ giữ nguyên', () => {
    expect(keyLabel('mobile')).toBe('Điện thoại');
    expect(keyLabel('/')).toBe('Nàng Tấm (trang chủ)');
    expect(keyLabel('unknown')).toBe('Không rõ');
    expect(keyLabel('VN')).toBe('Việt Nam');
    expect(keyLabel('/discover')).toBe('/discover');
  });
});
