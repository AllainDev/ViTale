'use client';

import { useEffect, useId, useRef, useState } from 'react';
import { ChevronDown, ScanLine } from 'lucide-react';
import { useActiveDoll } from '@/context/ActiveDollContext';
import { useChat } from '@/context/ChatContext';
import { format, tr } from '../../lib/i18n';
import { userMessage } from '../../lib/userError';
import type { OwnedDoll } from '../../lib/api';

interface DollSwitcherProps {
  /** "Mở khoá thêm búp bê" ⇒ mở máy quét. */
  onScanMore: () => void;
}

function dollName(d: OwnedDoll, language: string) {
  return language === 'vi' ? (d.nameVi ?? d.nameEn) : d.nameEn;
}

function Avatar({ doll, name, size }: { doll: OwnedDoll; name: string; size: number }) {
  return (
    <span
      className="inline-flex shrink-0 items-center justify-center overflow-hidden rounded-full bg-hong-phan/60 text-hong-sen font-heading"
      style={{ width: size, height: size, fontSize: size * 0.45 }}
      aria-hidden="true"
    >
      {doll.coverImageUrl
        // eslint-disable-next-line @next/next/no-img-element -- ảnh R2/ngoài, nhỏ
        ? <img src={doll.coverImageUrl} alt="" className="h-full w-full object-cover" />
        : name.charAt(0)}
    </span>
  );
}

/**
 * V12: nút chọn búp bê ở thanh trên Trợ lý 3D. 1 búp bê ⇒ chỉ hiện tên/ảnh + link mở khoá thêm;
 * ≥ 2 ⇒ listbox (bottom sheet trên mobile, popover từ sm).
 */
export function DollSwitcher({ onScanMore }: DollSwitcherProps) {
  const { dolls, active, select } = useActiveDoll();
  const { language, isSpeaking, isReasoning, isStreaming } = useChat();
  const t = tr(language);
  const ts = t.dollSwitcher;
  const [open, setOpen] = useState(false);
  const [focusIdx, setFocusIdx] = useState(0);
  const [error, setError] = useState('');
  const buttonRef = useRef<HTMLButtonElement>(null);
  const listRef = useRef<HTMLUListElement>(null);
  const listId = useId();

  const busy = isSpeaking || isReasoning || isStreaming;
  const multiple = dolls.length > 1;

  useEffect(() => {
    if (open) listRef.current?.focus();
  }, [open]);

  if (!active) return null;
  const activeName = dollName(active, language);
  const dateFmt = new Intl.DateTimeFormat(language === 'vi' ? 'vi-VN' : 'en-GB', { day: 'numeric', month: 'short', year: 'numeric' });

  const close = () => {
    setOpen(false);
    buttonRef.current?.focus();
  };

  const choose = async (d: OwnedDoll) => {
    close();
    setError('');
    try {
      await select(d.productId);
    } catch (err) {
      setError(userMessage(err, t));
    }
  };

  const toggle = () => {
    if (!multiple || busy) return;
    setFocusIdx(Math.max(0, dolls.findIndex(d => d.productId === active.productId)));
    setOpen(o => !o);
  };

  const onListKey = (e: React.KeyboardEvent) => {
    if (e.key === 'ArrowDown') { e.preventDefault(); setFocusIdx(i => (i + 1) % dolls.length); }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setFocusIdx(i => (i - 1 + dolls.length) % dolls.length); }
    else if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); void choose(dolls[focusIdx]); }
    else if (e.key === 'Escape') { e.preventDefault(); close(); }
  };

  return (
    <div className="relative">
      <div className="flex items-center gap-2">
        <button
          ref={buttonRef}
          type="button"
          onClick={toggle}
          aria-haspopup={multiple ? 'listbox' : undefined}
          aria-expanded={multiple ? open : undefined}
          aria-controls={multiple ? listId : undefined}
          aria-label={multiple ? `${ts.label}: ${activeName}` : activeName}
          aria-disabled={multiple && busy ? true : undefined}
          title={multiple && busy ? ts.busy : undefined}
          data-testid="doll-switcher"
          className={'flex h-10 items-center gap-2 rounded-full border border-hong-phan/70 bg-white/80 py-1 pl-1 pr-3 text-sm text-muc shadow-sm backdrop-blur ' +
            'dark:border-white/15 dark:bg-white/10 dark:text-kem ' +
            (multiple && !busy ? 'hover:border-hong-sen/60' : 'cursor-default') +
            ' focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50'}
        >
          <Avatar doll={active} name={activeName} size={32} />
          <span className="max-w-[9rem] truncate font-semibold">{activeName}</span>
          {multiple && <ChevronDown className={'h-4 w-4 transition-transform ' + (open ? 'rotate-180' : '')} aria-hidden="true" />}
        </button>
        {!multiple && (
          <button type="button" onClick={onScanMore}
            className="hidden items-center gap-1 rounded-full px-2 py-1 text-xs text-hong-sen hover:underline sm:inline-flex">
            <ScanLine className="h-3.5 w-3.5" aria-hidden="true" /> {ts.unlockMore}
          </button>
        )}
      </div>
      {error && <p role="alert" className="absolute left-0 top-full mt-1 whitespace-nowrap rounded bg-white/90 px-2 py-1 text-xs text-do-son">{error}</p>}

      {open && (
        <>
          <div className="fixed inset-0 z-40 bg-black/20 sm:bg-transparent" aria-hidden="true" onClick={close} />
          <div className="fixed inset-x-0 bottom-0 z-50 rounded-t-3xl border border-white/60 bg-white/75 p-3 shadow-xl backdrop-blur-xl
                          sm:absolute sm:inset-x-auto sm:bottom-auto sm:left-0 sm:top-full sm:mt-2 sm:w-72 sm:rounded-2xl
                          dark:bg-[#2A2320]/85 dark:border-white/15">
            <p className="px-2 pb-2 text-xs font-semibold uppercase tracking-wide text-chu-phu">{ts.label}</p>
            <ul
              ref={listRef}
              id={listId}
              role="listbox"
              tabIndex={-1}
              aria-label={ts.label}
              aria-activedescendant={`${listId}-${focusIdx}`}
              onKeyDown={onListKey}
              className="max-h-[50vh] space-y-1 overflow-y-auto focus:outline-none"
            >
              {dolls.map((d, i) => {
                const name = dollName(d, language);
                const selected = d.productId === active.productId;
                return (
                  <li
                    key={d.productId}
                    id={`${listId}-${i}`}
                    role="option"
                    aria-selected={selected}
                    onClick={() => void choose(d)}
                    onMouseEnter={() => setFocusIdx(i)}
                    className={'flex cursor-pointer items-center gap-3 rounded-xl p-2 ' +
                      (i === focusIdx ? 'bg-hong-phan/40 ' : '') + (selected ? 'ring-1 ring-hong-sen/40' : '')}
                  >
                    <Avatar doll={d} name={name} size={48} />
                    <span className="min-w-0 flex-1">
                      <span className="block truncate font-semibold text-muc dark:text-kem">{name}</span>
                      <span className="block text-xs text-chu-phu">{format(ts.unlockedOn, { date: dateFmt.format(new Date(d.claimedAt)) })}</span>
                    </span>
                    {selected && <span className="rounded-full bg-hong-sen/10 px-2 py-0.5 text-[11px] font-semibold text-hong-sen">{ts.current}</span>}
                  </li>
                );
              })}
            </ul>
            <button type="button" onClick={() => { close(); onScanMore(); }}
              className="mt-2 flex w-full items-center justify-center gap-1 rounded-xl px-2 py-2 text-sm font-semibold text-hong-sen hover:bg-hong-phan/30">
              <ScanLine className="h-4 w-4" aria-hidden="true" /> {ts.unlockMore}
            </button>
          </div>
        </>
      )}
    </div>
  );
}
