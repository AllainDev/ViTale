import { clearLocalAccountData } from '../localAccountData';
import { getPendingChat, savePendingChat } from '../pendingChat';

const ACCOUNT_KEYS = ['vitale_chat_sessions_v1', 'vitale_chat_session_id', 'vitale:pendingClaim', 'vitale_jwt'];

describe('clearLocalAccountData (FINDINGS V4-013)', () => {
  it('xoá mọi dữ liệu cục bộ gắn với tài khoản, giữ khoá khác', () => {
    for (const k of [...ACCOUNT_KEYS, 'unrelated']) localStorage.setItem(k, 'x');
    sessionStorage.setItem('vitale:serverQuota', 'x');
    savePendingChat('Phở ở đâu ngon?');

    clearLocalAccountData();

    for (const k of ACCOUNT_KEYS) expect(localStorage.getItem(k)).toBeNull();
    expect(sessionStorage.getItem('vitale:serverQuota')).toBeNull();
    expect(getPendingChat()).toBeNull();
    expect(localStorage.getItem('unrelated')).toBe('x');
  });
});
