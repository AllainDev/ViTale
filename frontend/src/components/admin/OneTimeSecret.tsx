'use client';

import { useState } from 'react';
import { Check, Copy, Eye, EyeOff } from 'lucide-react';

/** V16: hiện mật khẩu tạm 1 lần (đặt lại / tạo nhân viên) + nút sao chép + cảnh báo. */
export default function OneTimeSecret({ title, secret, hint, onClose }: {
  title: string;
  secret: string;
  hint?: string;
  onClose: () => void;
}) {
  const [show, setShow] = useState(false);
  const [copied, setCopied] = useState(false);

  return (
    <div className="rounded-2xl border border-amber-200 bg-amber-50 p-5 shadow-sm">
      <h2 className="font-semibold text-amber-900">{title}</h2>
      <div className="mt-3 flex items-center gap-2 rounded-lg border border-amber-300 bg-white p-3">
        <code className="flex-1 font-mono text-base text-amber-900">{show ? secret : '•'.repeat(Math.min(secret.length, 24))}</code>
        <button type="button" onClick={() => setShow(s => !s)} aria-label={show ? 'Ẩn' : 'Hiện'}
          className="rounded-md p-1.5 text-amber-700 hover:bg-amber-100">
          {show ? <EyeOff size={16} /> : <Eye size={16} />}
        </button>
        <button type="button" onClick={() => void navigator.clipboard.writeText(secret).then(() => { setCopied(true); setTimeout(() => setCopied(false), 1500); })}
          aria-label="Sao chép" className="rounded-md p-1.5 text-amber-700 hover:bg-amber-100">
          {copied ? <Check size={16} /> : <Copy size={16} />}
        </button>
      </div>
      <p className="mt-3 text-xs text-amber-900">
        {hint ?? 'Gửi giá trị này cho nhân viên qua kênh riêng. Đóng hộp thoại = không xem lại được.'}
      </p>
      <div className="mt-4 flex justify-end">
        <button type="button" onClick={onClose}
          className="rounded-md bg-amber-600 px-4 py-1.5 text-sm font-semibold text-white hover:bg-amber-700">Đóng</button>
      </div>
    </div>
  );
}