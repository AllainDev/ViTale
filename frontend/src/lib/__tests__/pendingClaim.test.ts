import { clearPendingClaim, getPendingClaim, hasPendingClaim, parseClaimInput, savePendingClaim } from '../pendingClaim';

const TOKEN = 'VID-ABCD-EFGH-JKMN';

describe('parseClaimInput', () => {
  it('đọc mã từ hash của URL /scan', () => {
    expect(parseClaimInput(`https://vitale.vn/scan#t=${TOKEN}`)).toBe(TOKEN);
  });

  it('đọc mã từ query ?t=', () => {
    expect(parseClaimInput(`https://vitale.com.vn/scan?t=${TOKEN}`)).toBe(TOKEN);
  });

  it('chữ thường ⇒ in hoa', () => {
    expect(parseClaimInput('vid-abcd-efgh-jkmn')).toBe(TOKEN);
    expect(parseClaimInput(`https://vitale.vn/scan#t=${TOKEN.toLowerCase()}`)).toBe(TOKEN);
  });

  it('dạng "#t=" và "t=" không có host', () => {
    expect(parseClaimInput(`#t=${TOKEN}`)).toBe(TOKEN);
    expect(parseClaimInput(`t=${TOKEN}`)).toBe(TOKEN);
  });

  it('mã thật đủ dài của TokenService', () => {
    const real = 'VID-0123A-BCDEF-GHJKM-NPQRS-TVWXY-Z1B2C3';
    expect(parseClaimInput(`https://vitale.com.vn/scan#t=${real}`)).toBe(real);
  });

  it('không giống mã ⇒ null', () => {
    expect(parseClaimInput('hello')).toBeNull();
    expect(parseClaimInput('https://vitale.vn/scan')).toBeNull();
    expect(parseClaimInput('')).toBeNull();
    expect(parseClaimInput(null)).toBeNull();
    expect(parseClaimInput('%E0%A4%A')).toBeNull();
  });
});

describe('mã chờ (localStorage, TTL 24 h)', () => {
  afterEach(() => {
    jest.restoreAllMocks();
    localStorage.clear();
  });

  it('save → get trả mã; clear ⇒ null', () => {
    savePendingClaim(TOKEN);
    expect(getPendingClaim()).toBe(TOKEN);
    expect(hasPendingClaim()).toBe(true);
    clearPendingClaim();
    expect(getPendingClaim()).toBeNull();
  });

  it('quá 24 h ⇒ null và khoá bị xoá', () => {
    const now = Date.now();
    jest.spyOn(Date, 'now').mockReturnValue(now);
    savePendingClaim(TOKEN);
    jest.spyOn(Date, 'now').mockReturnValue(now + 25 * 60 * 60 * 1000);
    expect(getPendingClaim()).toBeNull();
    expect(localStorage.getItem('vitale:pendingClaim')).toBeNull();
  });

  it('localStorage ném lỗi ⇒ không ném ra ngoài', () => {
    jest.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('quota'); });
    jest.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('denied'); });
    jest.spyOn(Storage.prototype, 'removeItem').mockImplementation(() => { throw new Error('denied'); });
    expect(() => savePendingClaim(TOKEN)).not.toThrow();
    expect(getPendingClaim()).toBeNull();
    expect(() => clearPendingClaim()).not.toThrow();
  });
});
