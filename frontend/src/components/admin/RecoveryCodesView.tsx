'use client';

import { useState } from 'react';

const primaryBtn =
  'h-12 w-full rounded-full bg-hong-sen text-white font-semibold disabled:opacity-60';

/** Hiển thị 10 mã khôi phục 2FA (đăng nhập lần đầu + tạo lại ở trang tài khoản). */
export default function RecoveryCodesView({ codes, onDone, doneLabel = 'Tiếp tục' }: { codes: string[]; onDone?: () => void; doneLabel?: string }) {
  const [confirmed, setConfirmed] = useState(false);
  const [copied, setCopied] = useState(false);

  const copyAll = async () => {
    try {
      await navigator.clipboard.writeText(codes.join('\n'));
      setCopied(true);
    } catch {
      setCopied(false);
    }
  };

  const download = () => {
    const blob = new Blob([codes.join('\n') + '\n'], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'vitale-ma-khoi-phuc.txt';
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="space-y-4">
      <p className="rounded-xl border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
        Mỗi mã chỉ dùng được một lần. Đây là lần duy nhất các mã được hiển thị.
      </p>
      <ul className="grid grid-cols-2 gap-2 font-mono text-sm text-muc">
        {codes.map(c => (
          <li key={c} data-testid="recovery-code" className="rounded-lg bg-giay-do px-3 py-2 text-center">{c}</li>
        ))}
      </ul>
      <div className="flex gap-2">
        <button type="button" onClick={copyAll} className="flex-1 h-10 rounded-full border border-hong-sen text-hong-sen text-sm font-semibold">
          {copied ? 'Đã sao chép' : 'Sao chép tất cả'}
        </button>
        <button type="button" onClick={download} className="flex-1 h-10 rounded-full border border-hong-sen text-hong-sen text-sm font-semibold">
          Tải file .txt
        </button>
      </div>
      {onDone && (
        <>
          <label className="flex items-start gap-2 text-sm text-muc">
            <input type="checkbox" checked={confirmed} onChange={e => setConfirmed(e.target.checked)} className="mt-1" />
            Tôi đã cất các mã này ở nơi an toàn
          </label>
          <button type="button" className={primaryBtn} disabled={!confirmed} onClick={onDone}>
            {doneLabel}
          </button>
        </>
      )}
    </div>
  );
}
