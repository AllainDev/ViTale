'use client';

/**
 * Nút VI/EN dạng 2 chữ gọn (TASK-R02 bước 5). Mỗi chữ là một nút riêng,
 * aria-pressed cho biết ngôn ngữ đang chọn, vùng bấm ≥ 44px.
 */
export type SiteLanguage = 'en' | 'vi';

export interface LanguageSwitchProps {
  language: SiteLanguage;
  onChange: (lang: SiteLanguage) => void;
  groupLabel: string;
  labels: { en: string; vi: string };
  className?: string;
}

export function LanguageSwitch({ language, onChange, groupLabel, labels, className = '' }: LanguageSwitchProps) {
  const options: { code: SiteLanguage; text: string; aria: string }[] = [
    { code: 'en', text: 'EN', aria: labels.en },
    { code: 'vi', text: 'VI', aria: labels.vi },
  ];
  return (
    <div role="group" aria-label={groupLabel} className={`flex items-center ${className}`}>
      {options.map((o) => {
        const active = language === o.code;
        return (
          <button
            key={o.code}
            type="button"
            aria-pressed={active}
            aria-label={o.aria}
            onClick={() => { if (!active) onChange(o.code); }}
            className="flex min-h-11 min-w-11 items-center justify-center px-1 text-sm font-bold"
          >
            <span
              className={
                active
                  ? 'border-b-2 border-vang-dat-dam pb-0.5 text-vang-dat-dam'
                  : 'border-b-2 border-transparent pb-0.5 text-nau-canh-gian hover:text-vang-dat-dam'
              }
            >
              {o.text}
            </span>
          </button>
        );
      })}
    </div>
  );
}

export default LanguageSwitch;
