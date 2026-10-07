'use client';
import type { QuotaStatus } from '@/lib/api/quota';
import { useLanguage } from '@/context/LanguageContext';
import { tr } from '@/lib/i18n';

type Props = {
  status: QuotaStatus | null;
};

function formatDuration(target: Date): string {
  const ms = target.getTime() - Date.now();
  if (ms <= 0) return '0m';
  const hours = Math.floor(ms / 3_600_000);
  const minutes = Math.floor((ms % 3_600_000) / 60_000);
  if (hours >= 1) return `${hours}h ${minutes}m`;
  return `${minutes}m`;
}

export function QuotaIndicator({ status }: Props) {
  // F-044 fix: dùng project i18n (`tr(lang)`) thay vì `useTranslations` từ next-intl —
  // layout không wrap NextIntlClientProvider, gây Runtime Error khi vào 3D Guide.
  const { language } = useLanguage();
  const t = tr(language).quota.indicator;
  if (!status) return null;

  const pct = status.limit > 0 ? status.used / status.limit : 0;
  const color = pct >= 1 ? 'text-red-600' : pct >= 0.8 ? 'text-amber-600' : 'text-stone-600';

  // {used} / {limit} placeholder thay thế thủ công (không dùng ICU formatter vì
  // next-intl không còn khả dụng).
  const labelText = t.label
    .replace('{used}', String(status.used))
    .replace('{limit}', String(status.limit));
  const resetsInText = status.windowResetsAt
    ? t.resetsIn.replace('{duration}', formatDuration(new Date(status.windowResetsAt)))
    : null;

  return (
    <div
      className={`flex items-center gap-2 text-xs ${color}`}
      data-testid="quota-indicator"
    >
      <span>{labelText}</span>
      {resetsInText && (
        <span className="opacity-70">· {resetsInText}</span>
      )}
      {status.isPremium && (
        <span className="rounded bg-amber-200 px-1.5 py-0.5 text-[10px] font-semibold uppercase">
          {t.premiumBadge}
        </span>
      )}
    </div>
  );
}