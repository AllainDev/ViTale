import type { ButtonHTMLAttributes } from 'react';

/**
 * Button — nút chuẩn của redesign (DESIGN-BRIEF mục 3, 6, 10).
 * - primary:   nền ngọc bích, chữ giấy dó, hover đậm hơn ~8%.
 * - secondary: viền 1.5px ngọc, chữ ngọc, nền trong suốt.
 * Bo viên thuốc (999px), cao tối thiểu 44px. Không tự thêm mũi tên "→".
 */
export type ButtonVariant = 'primary' | 'secondary';

const BASE =
  'inline-flex items-center justify-center gap-2 min-h-11 px-6 rounded-full border-[1.5px] ' +
  'font-sans text-base font-bold leading-tight text-center transition-colors ' +
  'disabled:opacity-50 disabled:cursor-not-allowed';

const VARIANTS: Record<ButtonVariant, string> = {
  primary:
    'bg-ngoc border-ngoc text-giay-do ' +
    'hover:bg-[color-mix(in_srgb,var(--color-ngoc),black_8%)] hover:border-[color-mix(in_srgb,var(--color-ngoc),black_8%)]',
  secondary: 'bg-transparent border-ngoc text-ngoc hover:bg-ngoc/5',
};

/** Class của nút — dùng cho <a>/<Link> muốn trông như Button. */
export function buttonClasses(variant: ButtonVariant = 'primary', fullWidth = false, extra = ''): string {
  return [BASE, VARIANTS[variant], fullWidth ? 'w-full' : '', extra].filter(Boolean).join(' ');
}

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant;
  fullWidth?: boolean;
}

export function Button({ variant = 'primary', fullWidth = false, className = '', type = 'button', ...rest }: ButtonProps) {
  return <button type={type} className={buttonClasses(variant, fullWidth, className)} {...rest} />;
}

export default Button;
