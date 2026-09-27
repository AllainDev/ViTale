import type { ButtonHTMLAttributes } from 'react';

/**
 * Button — nút chuẩn của redesign (DESIGN-BRIEF mục 3, 6, 10; bảng màu D8).
 * - primary:   nền hồng cánh sen, chữ trắng (5.4:1), hover đậm hơn ~8%.
 * - secondary: viền 1.5px hồng phấn, chữ hồng cánh sen, nền trắng → hồng nhạt khi rê chuột.
 * - soft:      nền vàng nhạt, viền vàng nón, chữ mực — nút phụ mềm.
 * Bo viên thuốc, cao tối thiểu 44px, nhấc nhẹ khi rê chuột (.btn-motion).
 */
export type ButtonVariant = 'primary' | 'secondary' | 'soft';

const BASE =
  'btn-motion inline-flex items-center justify-center gap-2 min-h-11 px-6 rounded-full border-[1.5px] ' +
  'font-sans text-base font-bold leading-tight text-center ' +
  'disabled:opacity-50 disabled:cursor-not-allowed';

const VARIANTS: Record<ButtonVariant, string> = {
  primary:
    'bg-hong-sen border-hong-sen text-white ' +
    'hover:bg-[color-mix(in_srgb,var(--color-hong-sen),black_8%)] hover:border-[color-mix(in_srgb,var(--color-hong-sen),black_8%)]',
  secondary: 'bg-white border-hong-phan text-hong-sen hover:bg-hong-nhat hover:border-hong-sen',
  soft: 'bg-vang-nhat border-vang-non text-muc hover:bg-vang-non',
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
