'use client';

import { useEffect, useState } from 'react';
import { Check, Copy } from 'lucide-react';
import { format, tr } from '../../lib/i18n';
import { formatVnd } from '../../lib/formatVnd';
import { pathFor } from '../../lib/routes';
import { getOrder, type OrderState, type QrOrder } from '../../lib/payments';

const POLL_MS = 3000;
const RECHECK_MS = 5 * 60_000;

const mmss = (ms: number) => {
  const s = Math.max(0, Math.ceil(ms / 1000));
  return `${String(Math.floor(s / 60)).padStart(2, '0')}:${String(s % 60).padStart(2, '0')}`;
};

/**
 * V4-18 (mục 8.2 bước 4 + 8.4): thông tin chuyển khoản + hỏi trạng thái 3 giây/lần khi tab đang hiện.
 * Dừng khi `paid` hoặc hết giờ ⇒ nút "kiểm tra lại" (hỏi thêm 5 phút).
 */
export default function PremiumQrPanel({ order, lang, onPaid }: {
  order: QrOrder;
  lang: 'en' | 'vi';
  /** Ổn định (useCallback) — đổi tham chiếu sẽ khởi động lại vòng hỏi. */
  onPaid: (state: OrderState) => void;
}) {
  const t = tr(lang).premium;
  const [deadline, setDeadline] = useState(() => Date.parse(order.expiresAt));
  const [now, setNow] = useState(() => Date.now());
  const [paid, setPaid] = useState(false);
  const [copied, setCopied] = useState<'acc' | 'content' | null>(null);
  const expired = now >= deadline;

  // Đồng hồ đếm ngược.
  useEffect(() => {
    if (paid) return;
    const id = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(id);
  }, [paid]);

  // Hỏi trạng thái: chỉ khi tab hiện, trước hạn, chưa trả.
  useEffect(() => {
    if (paid) return;
    let timer: ReturnType<typeof setInterval> | null = null;
    const stop = () => { if (timer) { clearInterval(timer); timer = null; } };
    const tick = async () => {
      if (Date.now() >= deadline) { stop(); setNow(Date.now()); return; }
      try {
        const s = await getOrder(order.code);
        if (s.status === 'paid') { stop(); setPaid(true); onPaid(s); }
      } catch { /* mạng chập chờn ⇒ hỏi lại lần sau */ }
    };
    const start = () => { if (!timer && !document.hidden && Date.now() < deadline) timer = setInterval(() => void tick(), POLL_MS); };
    const onVisibility = () => (document.hidden ? stop() : start());
    start();
    document.addEventListener('visibilitychange', onVisibility);
    return () => { stop(); document.removeEventListener('visibilitychange', onVisibility); };
  }, [deadline, paid, order.code, onPaid]);

  const copy = (key: 'acc' | 'content', text: string) => {
    void navigator.clipboard?.writeText(text).then(() => {
      setCopied(key);
      setTimeout(() => setCopied(null), 1500);
    });
  };
  const amount = formatVnd(order.amount, lang);
  const copyBtn = (key: 'acc' | 'content', text: string, label: string) => (
    <button type="button" onClick={() => copy(key, text)} aria-label={`${t.qr.copy}: ${label}`}
      className="inline-flex min-h-11 min-w-11 items-center justify-center gap-1 rounded-full border border-nau-go/30 px-3 text-xs text-muc hover:bg-kem focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
      {copied === key ? <Check className="h-4 w-4" aria-hidden /> : <Copy className="h-4 w-4" aria-hidden />}
      <span>{copied === key ? t.qr.copied : t.qr.copy}</span>
    </button>
  );
  const row = 'flex items-center justify-between gap-3 border-b border-nau-go/10 py-2 text-sm';

  return (
    <section className="space-y-4" aria-labelledby="qr-title">
      <h2 id="qr-title" className="font-serif text-2xl font-black text-muc">{t.qr.title}</h2>
      <div className="grid items-start gap-6 md:grid-cols-[auto_1fr]">
        <div className="mx-auto rounded-2xl border border-hong-phan/40 bg-white p-3 shadow-sm">
          {/* eslint-disable-next-line @next/next/no-img-element -- ảnh QR từ vietqr.app, kích thước cố định */}
          <img src={order.qrImageUrl} width={240} height={240} alt={format(t.qr.alt, { amount, bank: order.bankName })}
            className="h-60 w-60 max-w-full object-contain" />
        </div>
        <div className="space-y-3">
          <dl>
            <div className={row}><dt className="text-chu-phu">{t.qr.bank}</dt><dd className="text-muc">{order.bankName}</dd></div>
            <div className={row}>
              <dt className="text-chu-phu">{t.qr.accountNo}</dt>
              <dd className="flex items-center gap-2 text-muc"><span className="font-mono">{order.accountNo}</span>{copyBtn('acc', order.accountNo, t.qr.accountNo)}</dd>
            </div>
            {order.accountName && <div className={row}><dt className="text-chu-phu">{t.qr.accountName}</dt><dd className="text-muc">{order.accountName}</dd></div>}
            <div className={row}><dt className="text-chu-phu">{t.qr.amount}</dt><dd className="font-semibold text-muc">{amount}</dd></div>
            <div className={row}>
              <dt className="text-chu-phu">{t.qr.content}</dt>
              <dd className="flex items-center gap-2"><span className="font-mono text-lg font-bold tracking-wider text-hong-sen">{order.content}</span>{copyBtn('content', order.content, t.qr.content)}</dd>
            </div>
          </dl>
          <p className="text-sm font-semibold text-do-son">{t.qr.keepContent}</p>
          {order.accountName && <p className="text-xs text-chu-phu">{format(t.qr.recipient, { name: order.accountName })}</p>}
        </div>
      </div>

      {!paid && (expired ? (
        <div className="space-y-3">
          <button type="button" onClick={() => { setDeadline(Date.now() + RECHECK_MS); setNow(Date.now()); }}
            className="inline-flex min-h-11 w-full items-center justify-center rounded-full bg-hong-sen px-6 text-sm font-semibold text-white hover:bg-hong-sen/90 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-vang-non">
            {t.qr.checkAgain}
          </button>
          <p className="text-xs text-chu-phu">
            {format(t.qr.help, { code: order.code })}{' '}
            <a href={pathFor(lang, 'contact')} className="text-hong-sen underline">{t.qr.helpLink}</a>
          </p>
        </div>
      ) : (
        <p className="flex items-center justify-between text-sm text-chu-phu">
          <span>{t.qr.waiting}</span>
          <span className="font-mono">{format(t.qr.timeLeft, { time: mmss(deadline - now) })}</span>
        </p>
      ))}
    </section>
  );
}
