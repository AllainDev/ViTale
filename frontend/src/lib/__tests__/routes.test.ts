import { legacyTarget, pathFor, safeReturnTo, screenFromPath, swapLang } from '../routes';

describe('routes (V3-06)', () => {
  it('pathFor', () => {
    expect(pathFor('vi', 'collections')).toBe('/vi/dolls');
    expect(pathFor('en', 'assistant')).toBe('/en');
    expect(pathFor('en', 'home')).toBe('/en/discover');
    expect(pathFor('vi', 'profile')).toBe('/vi/account');
  });

  it('screenFromPath', () => {
    expect(screenFromPath('/en/')).toEqual({ lang: 'en', screen: 'assistant' });
    expect(screenFromPath('/en')).toEqual({ lang: 'en', screen: 'assistant' });
    expect(screenFromPath('/vi/discover')).toEqual({ lang: 'vi', screen: 'home' });
    expect(screenFromPath('/vi/login/')).toEqual({ lang: 'vi', screen: 'auth' });
    expect(screenFromPath(null)).toEqual({ lang: 'en', screen: 'assistant' });
    expect(screenFromPath('/vi/premium')).toEqual({ lang: 'vi', screen: 'premium' });
    expect(pathFor('en', 'premium')).toBe('/en/premium');
  });

  it('safeReturnTo chỉ nhận path nội bộ, không admin', () => {
    expect(safeReturnTo('//evil.com')).toBeNull();
    expect(safeReturnTo('/\\evil.com')).toBeNull();
    expect(safeReturnTo('https://evil.com')).toBeNull();
    expect(safeReturnTo('/admin/qr')).toBeNull();
    expect(safeReturnTo('/admin')).toBeNull();
    expect(safeReturnTo(null)).toBeNull();
    expect(safeReturnTo('/vi/dolls?doll=nang-tam')).toBe('/vi/dolls?doll=nang-tam');
  });

  it('legacyTarget giữ query khác', () => {
    expect(legacyTarget('?screen=collections&doll=nang-tam', 'en')).toBe('/en/dolls?doll=nang-tam');
    expect(legacyTarget('?screen=auth&reason=claim', 'vi')).toBe('/vi/login?reason=claim');
    expect(legacyTarget('', 'en')).toBe('/en');
    expect(legacyTarget('?screen=hack', 'en')).toBe('/en');
    expect(legacyTarget('?dev=1', 'en')).toBe('/en?dev=1');
  });

  it('swapLang', () => {
    expect(swapLang('/en/dolls?doll=a', 'vi')).toBe('/vi/dolls?doll=a');
    expect(swapLang('/en', 'vi')).toBe('/vi');
    expect(swapLang('/scan', 'vi')).toBe('/scan');
  });
});
