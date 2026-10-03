'use client';

import { type TextareaHTMLAttributes, type InputHTMLAttributes, type SelectHTMLAttributes, type ReactNode, forwardRef } from 'react';

interface FieldBase {
  label?: ReactNode;
  hint?: ReactNode;
  error?: string | null;
}

/** V19: input khuôn nổi khối (neumorphism). */
export const NeuInput = forwardRef<HTMLInputElement, FieldBase & InputHTMLAttributes<HTMLInputElement>>(
  ({ label, hint, error, className, id, ...rest }, ref) => (
    <label className="block">
      {label && <span className="mb-1 block text-xs font-medium text-muc">{label}{error && ' *'}</span>}
      <input ref={ref} id={id} {...rest} aria-invalid={!!error || undefined}
        className={`neu-input w-full text-muc placeholder:text-chu-phu/60 ${className ?? ''}`} />
      {error && <p className="mt-0.5 text-xs text-do-son" role="alert">{error}</p>}
      {!error && hint && <p className="mt-0.5 text-xs text-chu-phu">{hint}</p>}
    </label>
  )
);
NeuInput.displayName = 'NeuInput';

export const NeuTextarea = forwardRef<HTMLTextAreaElement, FieldBase & TextareaHTMLAttributes<HTMLTextAreaElement>>(
  ({ label, hint, error, className, id, ...rest }, ref) => (
    <label className="block">
      {label && <span className="mb-1 block text-xs font-medium text-muc">{label}{error && ' *'}</span>}
      <textarea ref={ref} id={id} {...rest} aria-invalid={!!error || undefined}
        className={`neu-input w-full resize-y text-muc placeholder:text-chu-phu/60 ${className ?? ''}`} />
      {error && <p className="mt-0.5 text-xs text-do-son" role="alert">{error}</p>}
      {!error && hint && <p className="mt-0.5 text-xs text-chu-phu">{hint}</p>}
    </label>
  )
);
NeuTextarea.displayName = 'NeuTextarea';

export const NeuSelect = forwardRef<HTMLSelectElement, FieldBase & SelectHTMLAttributes<HTMLSelectElement>>(
  ({ label, hint, error, className, id, children, ...rest }, ref) => (
    <label className="block">
      {label && <span className="mb-1 block text-xs font-medium text-muc">{label}{error && ' *'}</span>}
      <select ref={ref} id={id} {...rest}
        className={`neu-input w-full text-muc ${className ?? ''}`}>{children}</select>
      {error && <p className="mt-0.5 text-xs text-do-son" role="alert">{error}</p>}
      {!error && hint && <p className="mt-0.5 text-xs text-chu-phu">{hint}</p>}
    </label>
  )
);
NeuSelect.displayName = 'NeuSelect';