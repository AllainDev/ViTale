'use client';

/**
 * Nút EN/VI dạng công tắc viên thuốc (như bản cũ): rãnh xám nhạt, viên trắng
 * trượt sang ngôn ngữ đang chọn. Mỗi chữ là một nút riêng, aria-pressed cho biết
 * ngôn ngữ đang chọn, vùng bấm ≥ 44px.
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
  const index = options.findIndex((o) => o.code === language);
  return (
    <div role="group" aria-label={groupLabel} className={`relative flex min-h-11 items-center ${className}`}>
      <div className="relative flex rounded-full border border-hong-phan/60 bg-hong-nhat/60 p-[3px]">
        <span
          aria-hidden="true"
          className="lang-pill absolute bottom-[3px] left-[3px] top-[3px] w-9 rounded-full bg-white shadow-[0_2px_8px_-2px_rgba(184,58,114,0.35)]"
          style={{ transform: `translateX(${index * 100}%)` }}
        />
        {options.map((o) => {
          const active = language === o.code;
          return (
            <button
              key={o.code}
              type="button"
              aria-pressed={active}
              aria-label={o.aria}
              onClick={() => { if (!active) onChange(o.code); }}
              className={`relative z-10 flex h-7 w-9 items-center justify-center rounded-full text-[11px] font-extrabold tracking-[0.08em] transition-colors duration-300 before:absolute before:-inset-2 before:content-[''] ${
                active ? 'text-hong-sen' : 'text-chu-phu hover:text-hong-sen'
              }`}
            >
              {o.text}
            </button>
          );
        })}
      </div>
    </div>
  );
}

export default LanguageSwitch;
