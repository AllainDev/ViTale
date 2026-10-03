/** V24: formatters — Intl.DateTimeFormat/NumberFormat/RelativeTimeFormat theo ngôn ngữ. */
import { formatDate, formatDateTime, formatNumber, formatRelative, type Lang } from '../formatters';

describe('formatters', () => {
  describe('formatDate', () => {
    it('VI in ngày/tháng/năm theo vi-VN', () => {
      const out = formatDate('2026-10-02T17:30:00Z', 'vi');
      // vi-VN dạng rút gọn: "3 thg 10, 2026" hoặc đầy đủ "3 tháng 10, 2026"
      expect(out).toMatch(/th(áng|g)\s*10/);
      expect(out).toMatch(/2026/);
    });

    it('EN chứa tên tháng tiếng Anh', () => {
      const out = formatDate('2026-10-02T17:30:00Z', 'en');
      expect(out).toMatch(/October|Oct/);
      expect(out).toContain('2026');
    });
  });

  describe('formatDateTime', () => {
    it('kết hợp ngày + giờ', () => {
      const vi = formatDateTime('2026-10-02T17:30:00Z', 'vi');
      const en = formatDateTime('2026-10-02T17:30:00Z', 'en');
      expect(vi).toMatch(/th(áng|g)\s*10/);
      expect(en).toMatch(/October|Oct/);
      expect(vi).not.toBe(en);
    });
  });

  describe('formatNumber', () => {
    it('VI dùng dấu . hàng nghìn', () => {
      expect(formatNumber(1234567, 'vi')).toBe('1.234.567');
    });

    it('EN dùng dấu , hàng nghìn', () => {
      expect(formatNumber(1234567, 'en')).toBe('1,234,567');
    });
  });

  describe('formatRelative', () => {
    const now = new Date('2026-10-03T10:00:00Z').getTime();

    it('VI 5 phút trước', () => {
      expect(formatRelative('2026-10-03T09:55:00Z', 'vi', now)).toMatch(/trước|phút/);
    });

    it('EN 5 minutes ago', () => {
      expect(formatRelative('2026-10-03T09:55:00Z', 'en', now)).toMatch(/ago|minute/);
    });

    it('VI ngày mai', () => {
      expect(formatRelative('2026-10-04T10:00:00Z', 'vi', now)).toMatch(/mai|Ngày mai/);
    });

    it('EN tomorrow', () => {
      expect(formatRelative('2026-10-04T10:00:00Z', 'en', now)).toMatch(/tomorrow|in /);
    });

    it('> 7 ngày trả về formatDate', () => {
      const out = formatRelative('2026-09-01T10:00:00Z', 'en', now);
      expect(out).toMatch(/September|Sep/);
    });
  });
});