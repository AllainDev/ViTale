'use client';

import { CheckCircle2 } from 'lucide-react';
import { checkPassword } from '../../lib/passwordPolicy';
import type { Translations } from '../../lib/i18n';

/** V4-03: danh sách điều kiện mật khẩu (✓ khi đạt) — dùng chung cho đăng ký, đặt lại, đổi mật khẩu. */
export function PasswordChecklist({ password, t }: { password: string; t: Translations }) {
  if (!password) return null;
  const checks = checkPassword(password);
  const rows: Array<readonly [boolean, string]> = [
    [checks.minLength, t.auth.minChars],
    [checks.upper, t.auth.upperCase],
    [checks.lower, t.auth.lowerCase],
    [checks.number, t.auth.number],
    [checks.special, t.auth.specialChar],
  ];
  if (!checks.maxLength) rows.push([false, t.auth.maxChars]);
  return (
    <ul className="mt-3 space-y-1 text-xs" aria-live="polite">
      {rows.map(([ok, label]) => (
        <li key={label} className={`flex items-center ${ok ? 'text-green-600' : 'text-stone-500'}`}>
          {ok ? <CheckCircle2 className="mr-1 h-3 w-3" aria-hidden="true" /> : <span className="mr-1 h-3 w-3" aria-hidden="true" />}
          {label}
        </li>
      ))}
    </ul>
  );
}
