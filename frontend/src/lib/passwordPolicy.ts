/**
 * Mirror of backend WebApi/Validators/PasswordRules.cs (TASK-21).
 * Server remains the source of truth — this only drives the on-screen checklist.
 */
export const PASSWORD_MIN_LENGTH = 10;
export const PASSWORD_MAX_LENGTH = 128;

const SPECIAL_CHARS = "!@#$%^&*()_+-=[]{}|;:',.<>?/`~\\\"";

export interface PasswordChecks {
  minLength: boolean;
  maxLength: boolean;
  number: boolean;
  upper: boolean;
  lower: boolean;
  special: boolean;
}

export function checkPassword(p: string): PasswordChecks {
  return {
    minLength: p.length >= PASSWORD_MIN_LENGTH,
    maxLength: p.length <= PASSWORD_MAX_LENGTH,
    number: /[0-9]/.test(p),
    // So sánh hoa/thường thay cho \p{Lu}/\p{Ll} (tsconfig target ES2017) — vẫn đúng với chữ Việt có dấu
    upper: [...p].some((c) => c !== c.toLowerCase()),
    lower: [...p].some((c) => c !== c.toUpperCase()),
    special: [...p].some((c) => SPECIAL_CHARS.includes(c)),
  };
}

export function isPasswordValid(p: string): boolean {
  return Object.values(checkPassword(p)).every(Boolean);
}
