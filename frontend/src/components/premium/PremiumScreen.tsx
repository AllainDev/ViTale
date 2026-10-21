'use client';

import { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { Check } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../context/LanguageContext';
import { request } from '../../lib/api';
import { formatVnd } from '../../lib/formatVnd';
import { format, tr } from '../../lib/i18n';
import {
  cancelPayPal, createPayPalOrder, createQrOrder, formatPremiumDate, getOffer, getOrder, markSeen, paymentErrorMessage,
  type Offer, type OrderState, type QrOrder,
} from '../../lib/payments';
import { pathFor } from '../../lib/routes';
import type { ActiveScreen } from '../../types';
import { navigateTo } from '../dolls/PendingClaimRunner';
import UnlockCelebration from '../dolls/UnlockCelebration';
import BrocadeBand from '../ui/BrocadeBand';
import PremiumPayPalReturn from './PremiumPayPalReturn';
import PremiumQrPanel from './PremiumQrPanel';

type Lang = 'en' | 'vi';
const btnPrimary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-full bg-hong-sen px-6 text-sm font-semibold text-white transition-colors hover:bg-hong-sen/90 disabled:cursor-not-allowed disabled:opacity-40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-vang-non';
const card = 'overflow-hidden rounded-2xl border border-hong-phan/40 bg-white shadow-sm';
const badge = 'inline-block rounded-full font-sans border border-hong-phan bg-hong-nhat px-3 py-1 text-[10px] font-bold uppercase tracking-widest text-hong-sen';
const btnLine = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-full border border-nau-go/30 px-5 text-sm font-medium text-muc transition-colors hover:bg-kem disabled:cursor-not-allowed disabled:opacity-40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen';

/** Ảnh Nàng Tấm — búp bê duy nhất đang bán, "bản online" khi mua Premium (D6). */
export const NANG_TAM_IMAGE = '/images/dolls/nang-tam/nang-tam-trong-hop.webp';

type View = { kind: 'loading' } | { kind: 'choose' } | { kind: 'return'; code: string } | { kind: 'qr'; order: QrOrder }
  | { kind: 'paid'; premiumUntil: string | null; celebrate: boolean };

/**
 * V4-18: màn `/{lang}/premium` (docs/v4/10-THANH-TOAN-PREMIUM.md mục 6, 7.5, 8.2, 11.2).
 * Query đọc 1 lần khi mở: `?return=CODE` (PayPal duyệt xong), `?cancelled=CODE` (huỷ ở PayPal), `?qr=CODE` (tải lại trang QR).
 */
export default function PremiumScreen({ setActiveScreen }: { setActiveScreen: (screen: ActiveScreen) => void }) {
  const { language } = useLanguage();
  const lang: Lang = language === 'vi' ? 'vi' : 'en';
  const all = tr(lang);
  const t = all.premium;
  const { user } = useAuth();
  const [offer, setOffer] = useState<Offer | null | undefined>(undefined);
  const [view, setView] = useState<View>({ kind: 'loading' });
  const [consent, setConsent] = useState(false);
  const [busy, setBusy] = useState<'paypal' | 'qr' | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [resendLocked, setResendLocked] = useState(false);

  const clearQuery = useCallback(() => window.history.replaceState(null, '', pathFor(lang, 'premium')), [lang]);

  const onPaid = useCallback((s: OrderState) => {
    clearQuery();
    setView({ kind: 'paid', premiumUntil: s.premiumUntil, celebrate: true });
    void markSeen(s.code).catch(() => {});
  }, [clearQuery]);

  const backToChoose = useCallback(() => { clearQuery(); setView({ kind: 'choose' }); }, [clearQuery]);

  useEffect(() => {
    getOffer().then(setOffer, () => setOffer(null));
    const q = new URLSearchParams(window.location.search);
    const ret = q.get('return');
    const cancelled = q.get('cancelled');
    const qr = q.get('qr');
    if (ret) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- query chỉ đọc được sau khi mount
      setView({ kind: 'return', code: ret });
    } else if (cancelled) {
      void cancelPayPal(cancelled).catch(() => {});
      setNotice(t.cancelled);
      backToChoose();
    } else if (qr) {
      // Tải lại trang QR: đơn còn pending ⇒ API trả lại đúng đơn đó (không tạo mã mới).
      void (async () => {
        try {
          const s = await getOrder(qr);
          if (s.status === 'paid') return onPaid(s);
          if (s.status === 'pending') {
            const o = await createQrOrder(true, lang);
            if (o.code === s.code) return setView({ kind: 'qr', order: o });
          }
        } catch { /* về màn chọn */ }
        backToChoose();
      })();
    } else setView({ kind: 'choose' });
    // Chỉ chạy 1 lần khi mở màn.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // Bấm Back từ trang PayPal: trình duyệt khôi phục trang từ bfcache với nút vẫn khoá "Đang xử lý…" ⇒ mở khoá lại.
  useEffect(() => {
    const onShow = (e: PageTransitionEvent) => { if (e.persisted) setBusy(null); };
    window.addEventListener('pageshow', onShow);
    return () => window.removeEventListener('pageshow', onShow);
  }, []);

  const buy = async (kind: 'paypal' | 'qr') => {
    if (!consent || busy) return;
    setBusy(kind);
    setError(null);
    setNotice(null);
    try {
      if (kind === 'paypal') {
        const { approveUrl } = await createPayPalOrder(true, lang);
        navigateTo(approveUrl); // giữ nút khoá tới khi rời trang
        return;
      }
      const o = await createQrOrder(true, lang);
      window.history.replaceState(null, '', `${pathFor(lang, 'premium')}?qr=${encodeURIComponent(o.code)}`);
      setView({ kind: 'qr', order: o });
    } catch (e) {
      setError(paymentErrorMessage(e, lang));
    }
    setBusy(null);
  };

  const resend = async () => {
    if (!user?.email || resendLocked) return;
    setResendLocked(true);
    setError(null);
    try {
      await request<void>('/auth/resend-verification', { method: 'POST', body: JSON.stringify({ email: user.email }) });
      setNotice(all.authErrors.resendSent);
    } catch (e) {
      setError(paymentErrorMessage(e, lang));
      setResendLocked(false);
    }
  };

  const chat = () => setActiveScreen('assistant');

  const chooseContent = () => {
    if (offer === undefined) return <div className="h-32 animate-pulse rounded-xl bg-giay-do-dam" />;
    if (!offer?.enabled) {
      return (
        <div className="space-y-4" data-testid="premium-soon">
          <h2 className="font-serif text-xl text-muc">{t.comingSoonTitle}</h2>
          <p className="text-sm text-chu-phu">{t.comingSoonBody}</p>
          <button type="button" onClick={() => setActiveScreen('contact')} className={btnLine}>{t.contact}</button>
        </div>
      );
    }
    if (offer.reason === 'LOGIN_REQUIRED') {
      return (
        <div className="space-y-4">
          <p className="text-sm text-chu-phu">{t.loginBody}</p>
          <button type="button" onClick={() => setActiveScreen('auth')} className={btnPrimary}>{t.loginToBuy}</button>
        </div>
      );
    }
    if (offer.reason === 'EMAIL_UNVERIFIED') {
      return (
        <div className="space-y-4">
          <h2 className="font-serif text-xl text-muc">{t.verifyTitle}</h2>
          <p className="text-sm text-chu-phu">{t.verifyBody}</p>
          <button type="button" onClick={() => void resend()} disabled={resendLocked} className={btnLine}>{all.authErrors.resendVerification}</button>
        </div>
      );
    }
    if (offer.reason === 'OWNS_DOLL') {
      return (
        <div className="space-y-4">
          <h2 className="font-serif text-xl text-muc">{t.ownsDollTitle}</h2>
          <p className="text-sm text-chu-phu">{t.ownsDollBody}</p>
          <button type="button" onClick={chat} className={btnPrimary}>{t.chatNow}</button>
        </div>
      );
    }
    return (
      <div className="space-y-5">
        {offer.premiumUntil && (
          <p className="rounded-xl bg-kem px-4 py-3 text-sm text-muc">
            {format(t.activeUntil, { date: formatPremiumDate(offer.premiumUntil, lang), days: offer.days })}
          </p>
        )}
        <label className="flex cursor-pointer items-start gap-3 text-sm text-muc">
          <input type="checkbox" checked={consent} onChange={(e) => setConsent(e.target.checked)}
            className="mt-0.5 h-5 w-5 shrink-0 accent-hong-sen" />
          <span>{t.consent}</span>
        </label>
        <Link href="/terms#premium" className="-mt-2 ml-8 inline-block text-sm font-medium text-hong-sen underline-offset-2 hover:underline">{t.terms}</Link>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <button type="button" disabled={!consent || busy !== null} onClick={() => void buy('paypal')} className={btnPrimary}>
            {busy === 'paypal' ? t.processing : format(t.payPayPal, { price: offer.priceUsd })}
          </button>
          <button type="button" disabled={!consent || busy !== null} onClick={() => void buy('qr')} className={btnLine}>
            {busy === 'qr' ? t.processing : format(t.payQr, { price: formatVnd(offer.priceVnd, lang) })}
          </button>
        </div>
      </div>
    );
  };

  const statusLine = notice && <p role="status" className="rounded-xl bg-kem px-4 py-3 text-sm text-muc">{notice}</p>;
  const errorLine = error && <p role="alert" className="text-sm text-do-son">{error}</p>;

  if (view.kind === 'loading' || view.kind === 'choose') {
    // Chủ búp bê không cần mua ⇒ ẩn giá, quyền lợi và các bước mua.
    const selling = offer?.enabled === true && offer.reason !== 'OWNS_DOLL';
    const perks = selling ? [format(t.benefit, { limit: offer.premiumDailyLimit, days: offer.days }), t.perkStack, t.perkRefund, t.perkPay] : [];
    return (
      <div className="screen-enter mx-auto w-full max-w-5xl space-y-6 px-4 py-6 md:px-8 md:py-12">
        <article className={`${card} grid grid-cols-1 md:grid-cols-12`}>
          <div className="relative aspect-square bg-giay-do-dam md:col-span-5 md:aspect-auto md:min-h-[480px]">
            {/* eslint-disable-next-line @next/next/no-img-element -- ảnh tĩnh trong public/, site xuất tĩnh */}
            <img src={NANG_TAM_IMAGE} alt="Nàng Tấm" className="absolute inset-0 h-full w-full object-cover" />
            <div className="pointer-events-none absolute inset-x-0 bottom-0" aria-hidden="true">
              <BrocadeBand palette="kinh" cell={2} className="h-[10px] w-full opacity-90" />
            </div>
          </div>
          <div className="space-y-6 p-6 md:col-span-7 md:p-10">
            <header className="space-y-3">
              <span className={badge}>{t.title}</span>
              <h1 className="font-serif text-3xl font-black leading-tight text-muc md:text-4xl">{t.lead}</h1>
              <p className="leading-relaxed text-chu-phu">{t.intro}</p>
            </header>
            {selling && (
              <>
                <div>
                  <p className="flex flex-wrap items-baseline gap-x-2">
                    <span className="font-serif text-4xl font-black text-hong-sen">{formatVnd(offer.priceVnd, lang)}</span>
                    <span className="text-chu-phu">{format(t.priceUnit, { days: offer.days })}</span>
                  </p>
                  <p className="mt-1 text-sm text-chu-phu">{format(t.priceAlt, { price: offer.priceUsd })}</p>
                </div>
                <ul className="space-y-2.5">
                  {perks.map((p) => (
                    <li key={p} className="flex items-start gap-3 text-muc">
                      <Check className="mt-0.5 h-5 w-5 shrink-0 text-hong-sen" aria-hidden />
                      <span>{p}</span>
                    </li>
                  ))}
                </ul>
              </>
            )}
            {statusLine}
            <div className="border-t border-nau-go/10 pt-6">
              {view.kind === 'loading' ? <div className="h-32 animate-pulse rounded-xl bg-giay-do-dam" /> : chooseContent()}
            </div>
            {errorLine}
          </div>
        </article>
        {selling && (
          <>
            <section aria-labelledby="premium-steps" className={`${card} p-6 md:p-8`}>
              <h2 id="premium-steps" className="font-serif text-xl font-black text-muc">{t.stepsTitle}</h2>
              <ol className="mt-5 grid gap-4 sm:grid-cols-3">
                {[t.step1, t.step2, t.step3].map((s, i) => (
                  <li key={s} className="flex items-start gap-3">
                    <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-hong-nhat font-serif font-bold text-hong-sen" aria-hidden>{i + 1}</span>
                    <span className="pt-1 text-sm text-muc">{s}</span>
                  </li>
                ))}
              </ol>
            </section>
            <p className="text-center text-sm text-chu-phu">
              {t.dollNote}{' '}
              <Link href={pathFor(lang, 'collections')} className="font-medium text-hong-sen underline-offset-2 hover:underline">{t.dollLink}</Link>
            </p>
          </>
        )}
      </div>
    );
  }

  return (
    <div className="screen-enter mx-auto w-full px-4 py-6 md:px-8 md:py-12">
      <div className={`${card} mx-auto space-y-5 p-5 md:p-8 ${view.kind === 'qr' ? 'max-w-3xl' : 'max-w-xl'}`}>
        <h1 className={badge}>{t.title}</h1>
        {statusLine}
        {view.kind === 'return' && <PremiumPayPalReturn code={view.code} lang={lang} onPaid={onPaid} onRetry={backToChoose} />}
        {view.kind === 'qr' && (
          <>
            <PremiumQrPanel order={view.order} lang={lang} onPaid={onPaid} />
            <button type="button" onClick={backToChoose} className={btnLine}>{t.back}</button>
          </>
        )}
        {view.kind === 'paid' && (view.celebrate ? (
          <UnlockCelebration variant="online" language={lang} imageUrl={NANG_TAM_IMAGE} name="Nàng Tấm" premiumUntil={view.premiumUntil}
            onContinue={chat} onClose={() => setView({ ...view, celebrate: false })} />
        ) : (
          <div className="space-y-4">
            {view.premiumUntil && (
              <p role="status" className="text-muc">{format(all.celebrate.online, { date: formatPremiumDate(view.premiumUntil, lang) })}</p>
            )}
            <button type="button" onClick={chat} className={btnPrimary}>{t.chatNow}</button>
          </div>
        ))}
        {errorLine}
      </div>
    </div>
  );
}
