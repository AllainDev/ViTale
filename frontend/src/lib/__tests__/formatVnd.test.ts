import { displayVnd, formatVnd, parseVnd } from '../formatVnd';

const NBSP = ' ';

describe('parseVnd', () => {
  it.each([
    ['₫850,000', 850000],
    ['850.000 ₫', 850000],
    ['850000 VND', 850000],
    ['850k VND', 850000],
    ['210k', 210000],
    ['1,5tr', 1500000],
    ['2 triệu', 2000000],
    [450000, 450000],
  ])('%p → %p', (input, expected) => {
    expect(parseVnd(input)).toBe(expected);
  });

  it.each(['Contact', '', '   ', null, undefined, -5, Number.NaN])('%p → null', (input) => {
    expect(parseVnd(input as string | number | null | undefined)).toBeNull();
  });
});

describe('formatVnd', () => {
  it('uses comma grouping in English', () => {
    expect(formatVnd(850000, 'en')).toBe(`850,000${NBSP}₫`);
  });
  it('uses dot grouping in Vietnamese', () => {
    expect(formatVnd(850000, 'vi')).toBe(`850.000${NBSP}₫`);
  });
  it('never abbreviates to "k"', () => {
    expect(formatVnd(1000, 'en')).not.toMatch(/k/i);
  });
});

describe('displayVnd', () => {
  it('normalises legacy strings', () => {
    expect(displayVnd('850k VND', 'vi')).toBe(`850.000${NBSP}₫`);
  });
  it('returns null when there is no price', () => {
    expect(displayVnd('Contact', 'en')).toBeNull();
  });
});
