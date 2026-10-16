import { checkPassword, isPasswordValid, PASSWORD_MAX_LENGTH } from '../passwordPolicy';

// Cùng bộ ca với backend PasswordPolicyTests (TASK-21) để hai phía không lệch nhau.
describe('passwordPolicy', () => {
  it.each(['SecurePass123!', 'Con meo ngoi tren tham 2026!', 'Xin chào Hà Nội 2026!'])(
    'chấp nhận %s', (p) => expect(isPasswordValid(p)).toBe(true));

  it.each([
    ['Sec1!', 'minLength'],
    ['SecurePass123', 'special'],
    ['SecurePass!', 'number'],
    ['securepass123!', 'upper'],
    ['SECUREPASS123!', 'lower'],
  ] as const)('từ chối %s (thiếu %s)', (p, rule) => {
    expect(checkPassword(p)[rule]).toBe(false);
    expect(isPasswordValid(p)).toBe(false);
  });

  it('V4-03: các ca của task', () => {
    expect(isPasswordValid('Abcdefghi1!')).toBe(true);
    const short = checkPassword('short');
    expect([short.minLength, short.number, short.upper, short.special]).toEqual([false, false, false, false]);
    expect(checkPassword('Aa1!' + 'x'.repeat(125)).maxLength).toBe(false); // 129 ký tự
    expect(isPasswordValid('Abc defgh 1!')).toBe(true);
  });

  it('giới hạn độ dài tối đa', () => {
    expect(isPasswordValid('Aa1!' + 'x'.repeat(PASSWORD_MAX_LENGTH - 4))).toBe(true);
    expect(isPasswordValid('Aa1!' + 'x'.repeat(PASSWORD_MAX_LENGTH - 3))).toBe(false);
  });
});
