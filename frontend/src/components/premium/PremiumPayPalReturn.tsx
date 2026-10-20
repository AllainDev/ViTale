'use client';

import { useEffect, useState } from 'react';
import { tr } from '../../lib/i18n';
import { ApiError } from '../../lib/api';
import { capturePayPal, getOrder, paymentErrorMessage, type OrderState } from '../../lib/payments';

const POLL_MS = 3000;
const MAX_WAIT_MS = 2 * 60_000;

type Phase = { kind: 'confirming' } | { kind: 'slow' } | { kind: 'failed'; message: string };

/**
 * V4-18 (mục 7.5): quay về từ PayPal `?return=CODE` ⇒ capture (gọi lặp an toàn) ⇒ `paid` ⇒ onPaid.
 * `pending` ⇒ hỏi lại 3 giây/lần tối đa 2 phút ⇒ "PayPal đang xử lý". `failed`/`cancelled`/`expired` ⇒ báo + "Thử lại".
 * Mất mạng / lỗi server (PayPal có thể đã trừ tiền) ⇒ hỏi lại như `pending`, không mời mua lại ngay (tránh trả 2 lần).
 */
export default function PremiumPayPalReturn({ code, lang, onPaid, onRetry }: {
  code: string;
  lang: 'en' | 'vi';
  onPaid: (state: OrderState) => void;
  onRetry: () => void;
}) {
  const t = tr(lang).premium;
  const [phase, setPhase] = useState<Phase>({ kind: 'confirming' });

  useEffect(() => {
    let stopped = false;
    let timer: ReturnType<typeof setTimeout> | null = null;
    const started = Date.now();
    const again = () => {
      if (Date.now() - started >= MAX_WAIT_MS) setPhase({ kind: 'slow' });
      else timer = setTimeout(() => void getOrder(code).then(handle, fail), POLL_MS);
    };
    const handle = (s: OrderState) => {
      if (stopped) return;
      if (s.status === 'paid') onPaid(s);
      else if (s.status === 'pending') again();
      else setPhase({ kind: 'failed', message: t.failed });
    };
    const fail = (err: unknown) => {
      if (stopped) return;
      if (!(err instanceof ApiError) || err.status >= 500) again();
      else setPhase({ kind: 'failed', message: paymentErrorMessage(err, lang) });
    };
    void capturePayPal(code).then(handle, fail);
    return () => { stopped = true; if (timer) clearTimeout(timer); };
  }, [code, lang, onPaid, t.failed]);

  if (phase.kind === 'confirming') return <p role="status" className="text-center text-muc">{t.confirming}</p>;
  if (phase.kind === 'slow') return <p role="status" className="text-center text-muc">{t.paypalSlow}</p>;
  return (
    <div className="space-y-4 text-center">
      <p role="alert" className="text-do-son">{phase.message}</p>
      <button type="button" onClick={onRetry}
        className="inline-flex min-h-11 items-center justify-center rounded-full bg-hong-sen px-6 text-sm font-semibold text-white hover:bg-hong-sen/90 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-vang-non">
        {t.tryAgain}
      </button>
    </div>
  );
}
