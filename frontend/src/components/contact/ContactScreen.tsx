'use client';

import { Check, Copy, HelpCircle, KeyRound, Mail, MapPin, MessageCircle, Minus, Phone, Plus, ShoppingBag } from 'lucide-react';
import { CONTACT_EMAIL, CONTACT_PHONE, CONTACT_PHONE_TEL, SOCIAL_LINKS } from '../../lib/contactInfo';
import { FacebookIcon, TikTokIcon } from '../ui/SocialIcons';
import { GlassCard } from '../ui/GlassCard';
import { useEffect, useId, useMemo, useRef, useState } from 'react';
import Link from 'next/link';
import { useAuth } from '@/context/AuthContext';
import { useLanguage } from '@/context/LanguageContext';
import { AppBackground } from '../AppBackground';
import { HeritageStamp } from '../ui/HeritageStamp';
import { requestsApi, RequestApiError } from '@/lib/requestsApi';
import { fetchDolls } from '@/components/dolls/dollsApi'; import type { DollSummary } from '@/components/dolls/types';
import { applyAskAutoFill } from '../contactAutoFill';
import { ASK_DOLL_STORAGE_KEY } from '../contactAutoFill';
import { emptyContactForm, toRequestBody, todayIsoVN, topicToType, validateContact, type ContactFormState, type RequestType } from './contactForm';
import { format, tr } from '@/lib/i18n';
import { userMessage } from '@/lib/userError';

type SentState = { code: string; name: string; channel: string } | null;

const CHANNELS: { key: 'email' | 'phone' | 'whatsapp' | 'zalo'; label: string }[] = [
  { key: 'email', label: 'Email' },
  { key: 'phone', label: 'Điện thoại / Phone' },
  { key: 'whatsapp', label: 'WhatsApp' },
  { key: 'zalo', label: 'Zalo' },
];

const TYPES: { key: RequestType; Icon: typeof Mail }[] = [
  { key: 'Order', Icon: ShoppingBag },
  { key: 'ProductQuestion', Icon: HelpCircle },
  { key: 'AccountSupport', Icon: KeyRound },
  { key: 'Other', Icon: MessageCircle },
];

const typeLabel = (key: RequestType, t: ReturnType<typeof tr>): string => {
  switch (key) {
    case 'Order': return t.contactPage.types.order;
    case 'ProductQuestion': return t.contactPage.types.productQuestion;
    case 'AccountSupport': return t.contactPage.types.accountSupport;
    default: return t.contactPage.types.other;
  }
};

const channelLabel = (key: 'email' | 'phone' | 'whatsapp' | 'zalo', lang: string): string => {
  const vi = lang === 'vi';
  if (key === 'email') return 'email';
  if (key === 'phone') return vi ? 'điện thoại' : 'phone';
  return vi ? key.charAt(0).toUpperCase() + key.slice(1) : key.charAt(0).toUpperCase() + key.slice(1);
};

export default function ContactScreen() {
  const { user } = useAuth();
  const { language } = useLanguage();
  const t = tr(language);
  const today = useMemo(() => todayIsoVN(), []);
  const [form, setForm] = useState<ContactFormState>(emptyContactForm);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [dolls, setDolls] = useState<DollSummary[]>([]);
  const [submitting, setSubmitting] = useState(false);
  const [sent, setSent] = useState<SentState>(null);
  const [copied, setCopied] = useState(false);
  const [sendError, setSendError] = useState<string | null>(null);
  const submitRef = useRef<HTMLDivElement>(null);

  // Auto-fill từ DollsPage
  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const topic = params.get('type') ?? params.get('topic');
    let dollSlug: string | null = params.get('doll');
    if (!dollSlug) try { dollSlug = sessionStorage.getItem(ASK_DOLL_STORAGE_KEY); } catch { /* SSR */ }
    // eslint-disable-next-line react-hooks/set-state-in-effect -- tự điền từ URL/sessionStorage — chỉ đọc được sau khi mount
    setForm(prev => {
      const base = user?.isRegistered ? { ...prev, name: user.fullName?.trim() || prev.name, email: user.email?.trim() || prev.email } : prev;
      const typed = topicToType(topic);
      return applyAskAutoFill(base, typed, dollSlug, t.dolls.askMessage, t.dolls.orderMessage);
    });
  }, [user, t.dolls.askMessage, t.dolls.orderMessage]);

  useEffect(() => { fetchDolls().then(setDolls).catch(() => { /* fallback đã có */ }); }, []);

  // Chỉ búp bê có slug mới chọn được (phiếu gửi productSlug).
  const dollOptions = dolls.filter(d => d.productType === 'Doll' && d.slug);
  const labelId = useId();
  const fieldErr = (key: keyof ContactFormState) => errors[key]
    ? <p id={`contact-err-${key}`} role="alert" className="mt-1 text-xs text-do-son">{key === 'phone' && form.phone.trim() ? t.contactPage.phoneInvalid : t.contactPage.fieldRequired}</p>
    : null;

  const focusFirstError = (e: FieldErrors) => {
    const order: (keyof ContactFormState)[] = ['name', 'email', 'phone', 'productSlug', 'quantity', 'deliveryPlace', 'desiredDate', 'message'];
    const first = order.find(k => e[k]);
    if (first) document.getElementById(`contact-${first}`)?.focus();
  };

  const handleSubmit = (e: React.FormEvent) => { e.preventDefault(); void submit(); };
  const submit = async () => {
    if (submitting) return; // chống gửi 2 lần
    setSendError(null);
    const e = validateContact(form, today);
    setErrors(e);
    if (Object.keys(e).length > 0) { focusFirstError(e); return; }
    setSubmitting(true);
    try {
      const res = await requestsApi.create(toRequestBody(form, language as 'en' | 'vi') as unknown as Parameters<typeof requestsApi.create>[0]);
      const localChannelLabel = channelLabel(form.contactChannel, language);
      setSent({ code: res.code, name: form.name.trim(), channel: localChannelLabel });
      try { sessionStorage.removeItem(ASK_DOLL_STORAGE_KEY); } catch { /* ignore */ }
      submitRef.current?.scrollIntoView({ block: 'start' });
    } catch (err) {
      if (err instanceof RequestApiError && err.code === 'VALIDATION_ERROR' && err.details && typeof err.details.field === 'string') {
        const e2: FieldErrors = { [err.details.field]: true } as FieldErrors;
        setErrors(e2); focusFirstError(e2);
      }
      // V3-16: báo ngay dưới nút Gửi, giữ nguyên nội dung đã nhập.
      setSendError(userMessage(err, t));
    } finally {
      setSubmitting(false);
    }
  };

  const reset = () => { setForm(emptyContactForm); setSent(null); setErrors({}); setCopied(false); };

  const inputCls = (key: keyof ContactFormState) =>
    'min-h-11 w-full rounded-xl border bg-white px-3 py-2 text-sm transition-colors focus:outline-none focus:ring-2 ' +
    (errors[key] ? 'border-do-son focus:ring-do-son/30' : 'border-stone-300 focus:border-hong-sen focus:ring-hong-phan/50');

  if (sent) {
    return (
      <main className="relative min-h-[80vh] bg-giay-do">
        <AppBackground />
        <div ref={submitRef} className="relative z-10 mx-auto flex min-h-[80vh] max-w-xl flex-col items-center justify-center px-4 py-12 text-center">
          <HeritageStamp label={t.brandName} size={96} animate tone="onLight" ariaLabel="ViTale" />
          <h1 className="mt-6 font-heading text-3xl text-muc">{format(t.contactPage.thanksTitle, { name: sent.name })}</h1>
          <p className="mt-2 text-sm text-chu-phu">{format(t.contactPage.thanksBody, { channel: sent.channel })}</p>
          <div className="mt-6 flex items-center justify-center gap-2 rounded-full border border-hong-phan bg-white/80 px-4 py-2 backdrop-blur">
            <span className="text-xs text-chu-phu">{t.contactPage.requestCode}</span>
            <span className="font-mono text-lg font-bold tracking-widest text-hong-sen">{sent.code}</span>
            <button type="button"
              aria-label={t.contactPage.copyCode}
              onClick={() => { void navigator.clipboard.writeText(sent.code).then(() => { setCopied(true); setTimeout(() => setCopied(false), 1500); }); }}
              className="ml-2 inline-flex h-8 w-8 items-center justify-center rounded-full text-hong-sen hover:bg-hong-phan/40">
              {copied ? <Check className="h-4 w-4" aria-hidden="true" /> : <Copy className="h-4 w-4" aria-hidden="true" />}
            </button>
          </div>
          <button type="button" onClick={reset} className="mt-8 inline-flex h-11 items-center rounded-full bg-hong-sen px-6 text-sm font-semibold text-white shadow-md hover:opacity-90">
            {t.contactPage.sendAnother}
          </button>
        </div>
      </main>
    );
  }

  const todayStr = today;

  return (
    <main className="relative bg-giay-do">
      <AppBackground />
      <div ref={submitRef} className="relative z-10 mx-auto grid max-w-6xl grid-cols-1 gap-8 px-4 py-10 md:grid-cols-12 md:px-8">
        {/* Cột trái: thông tin liên hệ (chép từ Canvas). */}
        <div className="space-y-6 md:col-span-5">
          <div>
            <h1 className="font-heading text-3xl font-bold text-muc">{t.contactTitle}</h1>
            <p className="mt-3 text-sm leading-relaxed text-chu-phu">{t.contactPage.intro}</p>
          </div>
          {/* V3-16: mobile = hàng nút lớn Gọi · Email · Facebook · TikTok ở đầu trang (form ngay dưới). */}
          <ul className="grid list-none grid-cols-4 gap-2 p-0 md:hidden" aria-label={t.contactTitle}>
            {[
              { href: CONTACT_PHONE_TEL, label: t.contactPage.quickCall, aria: `${t.contactPage.callUs}: ${CONTACT_PHONE}`, icon: <Phone className="h-5 w-5" strokeWidth={1.75} aria-hidden="true" />, ext: false },
              { href: `mailto:${CONTACT_EMAIL}`, label: t.contactPage.quickEmail, aria: `${t.contactPage.emailUs}: ${CONTACT_EMAIL}`, icon: <Mail className="h-5 w-5" strokeWidth={1.75} aria-hidden="true" />, ext: false },
              ...SOCIAL_LINKS.map((l) => ({
                href: l.href, ext: true,
                label: l.key === 'facebook' ? 'Facebook' : 'TikTok',
                aria: l.key === 'facebook' ? t.contactPage.onFacebook : t.contactPage.onTiktok,
                icon: l.key === 'facebook' ? <FacebookIcon /> : <TikTokIcon />,
              })),
            ].map((b) => (
              <li key={b.href}>
                <a href={b.href} aria-label={b.aria} {...(b.ext ? { target: '_blank', rel: 'noopener noreferrer' } : {})}
                  className="flex min-h-16 flex-col items-center justify-center gap-1 rounded-2xl border border-white/60 bg-white/70 text-xs font-semibold text-muc backdrop-blur-md focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
                  <span className="text-hong-sen">{b.icon}</span>{b.label}
                </a>
              </li>
            ))}
          </ul>
          <GlassCard className="hidden space-y-4 p-5 text-xs text-stone-600 md:block">
            <div className="flex items-start gap-3">
              <Mail className="mt-0.5 h-4 w-4 shrink-0 text-hong-sen" aria-hidden="true" />
              <div>
                <h2 className="text-sm font-bold text-muc">{t.contactPage.emailUs}</h2>
                <a href={`mailto:${CONTACT_EMAIL}`} className="text-sm text-chu-phu hover:underline">{CONTACT_EMAIL}</a>
              </div>
            </div>
            <div className="flex items-start gap-3">
              <Phone className="mt-0.5 h-4 w-4 shrink-0 text-hong-sen" aria-hidden="true" />
              <div>
                <h2 className="text-sm font-bold text-muc">{t.contactPage.callUs}</h2>
                <a href={CONTACT_PHONE_TEL} className="text-sm text-chu-phu hover:underline">{CONTACT_PHONE}</a>
              </div>
            </div>
            {SOCIAL_LINKS.length > 0 && (
              <div>
                <h2 className="text-sm font-bold text-muc">{t.contactPage.followUs}</h2>
                <ul className="mt-2 flex list-none gap-2 p-0">
                  {SOCIAL_LINKS.map((l) => (
                    <li key={l.key}>
                      <a href={l.href} target="_blank" rel="noopener noreferrer"
                        aria-label={l.key === 'facebook' ? t.contactPage.onFacebook : t.contactPage.onTiktok}
                        className="grid h-11 w-11 place-items-center rounded-full border border-muc/15 text-muc transition-colors hover:border-hong-sen hover:text-hong-sen focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
                        {l.key === 'facebook' ? <FacebookIcon /> : <TikTokIcon />}
                      </a>
                    </li>
                  ))}
                </ul>
              </div>
            )}
            {t.contactPage.address && (
              <div className="flex items-start gap-3">
                <MapPin className="mt-0.5 h-4 w-4 shrink-0 text-hong-sen" aria-hidden="true" />
                <div>
                  <h2 className="text-sm font-bold text-muc">{t.contactPage.visitUs}</h2>
                  <p className="text-sm text-chu-phu">{t.contactPage.address}</p>
                </div>
              </div>
            )}
          </GlassCard>
        </div>

        {/* Cột phải: form. */}
        <div className="md:col-span-7">
          <GlassCard className="p-6 md:p-8">
            <h2 className="font-heading text-lg font-bold text-muc border-b pb-2 mb-6">{t.contactPage.inquiryType}</h2>
            <form noValidate onSubmit={handleSubmit} className="space-y-5 text-sm text-stone-700">
              <div role="radiogroup" aria-labelledby={labelId} className="flex flex-wrap gap-2">
                <span id={labelId} className="sr-only">{t.contactPage.inquiryType}</span>
                {TYPES.map(({ key, Icon }) => (
                  <button key={key} type="button" role="radio" aria-checked={form.type === key}
                    onClick={() => setForm(prev => ({ ...prev, type: key }))}
                    className={'inline-flex min-h-11 items-center gap-1.5 rounded-full border px-4 py-2 text-xs font-semibold transition-colors ' +
                      (form.type === key ? 'border-hong-sen bg-hong-sen/10 text-hong-sen' : 'border-stone-300 bg-white text-stone-700 hover:border-hong-sen/40')}>
                    <Icon className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" /> {typeLabel(key, t)}
                  </button>
                ))}
              </div>

              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <div>
                  <label htmlFor="contact-name" className="mb-1 block text-xs font-bold text-muc">{t.fullname} *</label>
                  <input id="contact-name" type="text" aria-describedby={errors.name ? 'contact-err-name' : undefined} aria-invalid={!!errors.name} value={form.name}
                    onChange={e => setForm(prev => ({ ...prev, name: e.target.value }))} placeholder={t.contactPage.namePlaceholder} className={inputCls('name')} />
                  {fieldErr('name')}
                </div>
                <div>
                  <label htmlFor="contact-email" className="mb-1 block text-xs font-bold text-muc">{t.emailAddr} *</label>
                  <input id="contact-email" type="email" aria-describedby={errors.email ? 'contact-err-email' : undefined} aria-invalid={!!errors.email} value={form.email}
                    onChange={e => setForm(prev => ({ ...prev, email: e.target.value }))} placeholder={t.contactPage.emailPlaceholder} className={inputCls('email')} />
                  {fieldErr('email')}
                </div>
              </div>

              <fieldset>
                  <legend className="mb-1 block text-xs font-bold text-muc">{t.contactPage.channel}</legend>
                  <div className="flex flex-wrap gap-2">
                    {CHANNELS.map(c => (
                      <label key={c.key} className={'inline-flex cursor-pointer items-center gap-2 rounded-full border px-3 py-1.5 text-xs ' +
                        (form.contactChannel === c.key ? 'border-hong-sen bg-hong-sen/10 text-hong-sen' : 'border-stone-300 bg-white text-stone-700')}>
                        <input type="radio" name="contact-channel" value={c.key} checked={form.contactChannel === c.key}
                          onChange={() => setForm(prev => ({ ...prev, contactChannel: c.key }))} className="sr-only" />
                        {c.label}
                      </label>
                    ))}
                  </div>
                  {form.contactChannel !== 'email' && (
                    <div className="mt-2">
                      <input id="contact-phone" type="tel" autoComplete="tel" value={form.phone}
                        aria-describedby={errors.phone ? 'contact-err-phone' : undefined} aria-invalid={!!errors.phone}
                        onChange={e => setForm(prev => ({ ...prev, phone: e.target.value }))} placeholder={t.contactPage.phoneLabel} className={inputCls('phone')} />
                      {fieldErr('phone')}
                    </div>
                  )}
                </fieldset>

              {form.type === 'Order' && (
                <div className="space-y-4 rounded-xl border border-amber-200/60 bg-amber-50/40 p-4">
                  <div>
                    <label htmlFor="contact-productSlug" className="mb-1 block text-xs font-bold text-muc">{t.contactPage.chooseDoll} *</label>
                    <select id="contact-productSlug" value={form.productSlug}
                      onChange={e => setForm(prev => ({ ...prev, productSlug: e.target.value }))} className={inputCls('productSlug')}>
                      <option value="">—</option>
                      {dollOptions.map(d => <option key={d.slug} value={d.slug!}>{language === 'vi' ? d.vietnameseTitle || d.title : d.title}</option>)}
                    </select>
                    {fieldErr('productSlug')}
                  </div>
                  <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                    <div>
                      <label htmlFor="contact-quantity" className="mb-1 block text-xs font-bold text-muc">{t.contactPage.quantity} *</label>
                      <div className="flex items-center gap-2">
                        <button type="button" aria-label="-" onClick={() => setForm(prev => ({ ...prev, quantity: Math.max(1, prev.quantity - 1) }))}
                          className="inline-flex h-9 w-9 items-center justify-center rounded-full border border-stone-300 text-muc hover:bg-stone-100">
                          <Minus className="h-4 w-4" aria-hidden="true" />
                        </button>
                        <input id="contact-quantity" type="number" min={1} max={50} value={form.quantity}
                          onChange={e => setForm(prev => ({ ...prev, quantity: Number(e.target.value) || 1 }))} className="h-9 w-16 rounded-md border border-stone-300 text-center text-sm" />
                        <button type="button" aria-label="+" onClick={() => setForm(prev => ({ ...prev, quantity: Math.min(50, prev.quantity + 1) }))}
                          className="inline-flex h-9 w-9 items-center justify-center rounded-full border border-stone-300 text-muc hover:bg-stone-100">
                          <Plus className="h-4 w-4" aria-hidden="true" />
                        </button>
                      </div>
                      {fieldErr('quantity')}
                    </div>
                    <div>
                      <label htmlFor="contact-desiredDate" className="mb-1 block text-xs font-bold text-muc">{t.contactPage.desiredDate}</label>
                      <input id="contact-desiredDate" type="date" min={todayStr} value={form.desiredDate}
                        onChange={e => setForm(prev => ({ ...prev, desiredDate: e.target.value }))} className={inputCls('desiredDate')} />
                      {fieldErr('desiredDate')}
                    </div>
                  </div>
                  <div>
                    <label htmlFor="contact-deliveryPlace" className="mb-1 block text-xs font-bold text-muc">{t.contactPage.deliveryPlace} *</label>
                    <input id="contact-deliveryPlace" type="text" placeholder={t.contactPage.deliveryPlaceHint} value={form.deliveryPlace}
                      onChange={e => setForm(prev => ({ ...prev, deliveryPlace: e.target.value }))} className={inputCls('deliveryPlace')} />
                    {fieldErr('deliveryPlace')}
                  </div>
                </div>
              )}

              {form.type === 'ProductQuestion' && (
                <div>
                  <label htmlFor="contact-productSlug-q" className="mb-1 block text-xs font-bold text-muc">{t.contactPage.chooseDoll}</label>
                  <select id="contact-productSlug-q" value={form.productSlug}
                    onChange={e => setForm(prev => ({ ...prev, productSlug: e.target.value }))} className={inputCls('productSlug')}>
                    <option value="">{t.contactPage.generalQuestion}</option>
                    {dollOptions.map(d => <option key={d.slug} value={d.slug!}>{language === 'vi' ? d.vietnameseTitle || d.title : d.title}</option>)}
                  </select>
                </div>
              )}

              {form.type === 'AccountSupport' && (
                <div>
                  <label htmlFor="contact-accountEmail" className="mb-1 block text-xs font-bold text-muc">{t.contactPage.accountEmail}</label>
                  <input id="contact-accountEmail" type="email" value={form.accountEmail || form.email}
                    onChange={e => setForm(prev => ({ ...prev, accountEmail: e.target.value }))} placeholder={t.contactPage.emailPlaceholder} className={inputCls('accountEmail')} />
                </div>
              )}

              <div>
                <label htmlFor="contact-message" className="mb-1 block text-xs font-bold text-muc">{t.message} *</label>
                <textarea id="contact-message" rows={4} maxLength={4000} value={form.message}
                  aria-describedby={errors.message ? 'contact-err-message' : undefined} aria-invalid={!!errors.message}
                  onChange={e => setForm(prev => ({ ...prev, message: e.target.value }))} placeholder={t.contactPage.messagePlaceholder}
                  className={inputCls('message') + ' resize-none leading-relaxed'} />
                <div className="mt-1 flex items-center justify-between">
                  {fieldErr('message')}
                  <span className="text-[10px] text-chu-phu">{format(t.contactPage.messageCount, { n: form.message.length })}</span>
                </div>
              </div>

              <input type="text" name="website" tabIndex={-1} autoComplete="off" aria-hidden="true" value={form.website}
                onChange={e => setForm(prev => ({ ...prev, website: e.target.value }))}
                className="absolute h-0 w-0 opacity-0" style={{ left: '-9999px' }} />

              <div className="flex items-center justify-between">
                <Link href="/" className="text-xs text-chu-phu underline-offset-4 hover:underline">← {t.errors.backHome}</Link>
                <button type="submit" disabled={submitting} aria-busy={submitting}
                  className="inline-flex h-11 items-center justify-center rounded-full bg-hong-sen px-6 text-sm font-semibold text-white shadow-md hover:opacity-90 disabled:opacity-60">
                  {submitting ? t.contactPage.sending : t.sendBtn}
                </button>
              </div>
              {sendError && <p role="alert" className="text-right text-sm text-do-son">{sendError}</p>}
            </form>
          </GlassCard>
        </div>
      </div>
    </main>
  );
}

type FieldErrors = Partial<Record<keyof ContactFormState, true>>;