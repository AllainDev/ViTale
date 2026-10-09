'use client';

import { HeritageStamp } from '../ui/HeritageStamp';
import { format, type Translations } from '../../lib/i18n';
import { stampTilt, type ProvinceCell, type Progress } from './achievements';

/** Tiến độ vẽ như đường chỉ khâu: nét đứt mờ cả dòng, nét đứt đỏ son tới % đã đạt. */
export function Stitch({ progress, label }: { progress: Progress; label: string }) {
  const pct = progress.total ? Math.round((progress.done / progress.total) * 100) : 0;
  return (
    <div className="flex items-center gap-3" role="img" aria-label={label}>
      <div className="relative h-0 flex-1 border-t-2 border-dashed border-nau-go/25">
        <div className="absolute -top-[2px] left-0 border-t-2 border-dashed border-do-son" style={{ width: `${pct}%` }} />
      </div>
      <span className="shrink-0 text-sm tabular-nums text-nau-go" aria-hidden>{progress.done}/{progress.total}</span>
    </div>
  );
}

interface Props {
  title: string;
  cells: ProvinceCell[];
  progress: Progress;
  names: Record<string, string>;
  language: 'vi' | 'en';
  t: Translations['passportBook'];
  justStamped?: string | null;
  onOpen?: (code: string) => void;
}

/** V3-13: dấu theo miền — mỗi tỉnh 1 ô: trống (mờ) · có điểm đến (khung nét đứt) · đã check-in (dấu son). */
export function StampGrid({ title, cells, progress, names, language, t, justStamped, onOpen }: Props) {
  const date = (iso: string) => new Date(iso).toLocaleDateString(language === 'vi' ? 'vi-VN' : 'en-GB', { day: '2-digit', month: '2-digit', year: 'numeric' });
  return (
    <div>
      <h2 className="font-serif text-2xl text-muc">{title}</h2>
      <div className="mb-4 mt-2"><Stitch progress={progress} label={format(t.regionShort, { region: title, ...progress })} /></div>
      <ul className="grid grid-cols-3 gap-2 lg:grid-cols-4">
        {cells.map((c) => {
          const name = names[c.code] ?? c.code;
          const places = format(t.places, { visited: c.visited, total: c.total });
          if (c.state === 'empty') {
            return (
              <li key={c.code} data-cell={c.code} data-state="empty"
                className="flex min-h-[104px] flex-col items-center justify-center rounded-xl border border-nau-go/15 p-2 text-center opacity-45">
                <span className="text-xs font-medium leading-tight">{name}</span>
                <span className="mt-1 text-[11px] text-nau-go">{t.noPlaces}</span>
              </li>
            );
          }
          const stamped = c.state === 'stamped';
          return (
            <li key={c.code} data-cell={c.code} data-state={c.state}>
              <button
                type="button"
                onClick={() => onOpen?.(c.code)}
                aria-label={format(t.openProvince, { province: name, visited: c.visited, total: c.total })}
                className={`flex min-h-[104px] w-full flex-col items-center justify-center rounded-xl p-2 text-center transition-colors hover:bg-kem focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen ${stamped ? '' : 'border-2 border-dashed border-nau-go/45'}`}
              >
                {stamped ? (
                  <>
                    <span className={justStamped === c.code ? 'stamp-drop' : undefined}>
                      <HeritageStamp label={name} size={58} rotation={stampTilt(c.code)} />
                    </span>
                    <span className="mt-1 text-[11px] leading-tight text-nau-go">{c.lastAt && date(c.lastAt)}</span>
                    <span className="text-[11px] font-medium leading-tight text-do-son">{places}</span>
                  </>
                ) : (
                  <>
                    <span className="text-xs font-medium leading-tight">{name}</span>
                    <span className="mt-1 text-[11px] text-nau-go">{places}</span>
                  </>
                )}
              </button>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
