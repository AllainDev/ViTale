'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../context/LanguageContext';
import { request, type OwnedDoll } from '../../lib/api';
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
import { GlassCard } from '../ui/GlassCard';
import PremiumPayPalReturn from './PremiumPayPalReturn';
import PremiumQrPanel from './PremiumQrPanel';

type Lang = 'en' | 'vi';
const btnPrimary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-full bg-hong-sen px-6 text-sm font-semibold text-white transition-colors hover:bg-hong-sen/90 disabled:cursor-not-allowed disabled:opacity-40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-vang-non';
const btnLine = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-full border border-nau-go/30 px-5 text-sm font-medium text-muc transition-colors hover:bg-kem disabled:cursor-not-allowed disabled:opacity-40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen';

/** Búp bê duy nhất đang bán — "bản online" khi mua Premium (D6). */
const NANG_TAM: OwnedDoll = {
  productId: '', slug: 'nang-tam', nameEn: 'Nàng Tấm', nameVi: 'Nàng Tấm',
  coverImageUrl: '/images/dolls/nang-tam/nang-tam-trong-hop.webp', claimedAt: '', model: null,
};

/** Hiệu ứng mở khoá (tạm dùng UnlockCelebration — V4-19 thay) + nút "Trò chuyện với Nàng Tấm". */
export function PremiumCelebration({ lang, premiumUntil, onChat }: { lang: Lang; premiumUntil: string | null; onChat: () => void }) {
  const t = tr(lang).premium;
  return (
    <div className="space-y-6 text-center" data-testid="premium-celebration">
      <p className="font-heading text-3xl text-hong-sen">{t.celebrateTitle}</p>
      <UnlockCelebration doll={NANG_TAM} language={lang}
        caption={premiumUntil ? format(t.celebrateCaption, { date: formatPremiumDate(premiumUntil, lang) }) : ''} />
      <button type="button" onClick={onChat} className={btnPrimary}>{t.chatNow}</button>
    </div>
  );
}

/** Hộp chúc mừng cho đơn đã trả mà chưa chiếu (usePaymentCelebration trong Canvas). */
export function PremiumCelebrationDialog({ lang, premiumUntil, onChat, onClose }: {
  lang: Lang; premiumUntil: string | null; onChat: () => void; onClose: () => void;
}) {
  const panelRef = useRef<HTMLDivElement>(null);
  useEffect(() => { panelRef.current?.focus({ preventScroll: true }); }, []);
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-muc/30 p-4 backdrop-blur-sm"
      role="dialog" aria-modal="true" aria-label={tr(lang).premium.celebrateTitle}>
      <div ref={panelRef} tabIndex={-1} className="w-full max-w-sm rounded-3xl bg-white/90 p-6 shadow-xl focus:outline-none">
        <PremiumCelebration lang={lang} premiumUntil={premiumUntil} onChat={onChat} />
        <button type="button" onClick={onClose} className={`${btnLine} mt-3 w-full`}>{tr(lang).ui.close}</button>
      </div>
    </div>
  );
}

type View = { kind: 'loading' } | { kind: 'choose' } | { kind: 'return'; code: string } | { kind: 'qr'; order: QrOrder }
  | { kind: 'paid'; premiumUntil: string | null };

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
    setView({ kind: 'paid', premiumUntil: s.premiumUntil });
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
        <p className="text-muc">{format(t.benefit, { limit: offer.premiumDailyLimit, days: offer.days })}</p>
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

  return (
    <div className="screen-enter mx-auto w-full max-w-xl p-4 md:p-10">
      <GlassCard strong className="space-y-5 p-5 md:p-8">
        <header>
          <h1 className="font-heading text-3xl text-muc">{t.title}</h1>
          <p className="mt-1 text-sm text-chu-phu">{t.lead}</p>
        </header>
        {notice && <p role="status" className="rounded-xl bg-kem px-4 py-3 text-sm text-muc">{notice}</p>}
        {view.kind === 'loading' && <div className="h-32 animate-pulse rounded-xl bg-giay-do-dam" />}
        {view.kind === 'choose' && chooseContent()}
        {view.kind === 'return' && <PremiumPayPalReturn code={view.code} lang={lang} onPaid={onPaid} onRetry={backToChoose} />}
        {view.kind === 'qr' && (
          <>
            <PremiumQrPanel order={view.order} lang={lang} onPaid={onPaid} />
            <button type="button" onClick={backToChoose} className={btnLine}>{t.back}</button>
          </>
        )}
        {view.kind === 'paid' && <PremiumCelebration lang={lang} premiumUntil={view.premiumUntil} onChat={chat} />}
        {error && <p role="alert" className="text-sm text-do-son">{error}</p>}
      </GlassCard>
    </div>
  );
}
