import { Stamp, Mountain, Landmark, Sailboat, Route, MessageCircleHeart, Gift, Map as MapIcon, type LucideIcon } from 'lucide-react';
import { format, type Translations } from '../../lib/i18n';
import type { Achievement, AchievementKey } from './achievements';

const ICON: Record<AchievementKey, LucideIcon> = {
  firstStamp: Stamp, north: Mountain, central: Landmark, south: Sailboat,
  crossCountry: Route, metTam: MessageCircleHeart, dollOwner: Gift, all34: MapIcon,
};

/** V3-13: thành tựu = tem thị thực chữ nhật răng cưa. Chưa đạt ⇒ xám + gợi ý cách đạt. */
export function VisaStamps({ items, t }: { items: Achievement[]; t: Translations['passportBook'] }) {
  return (
    <div>
      <h2 className="mb-4 font-serif text-2xl text-muc">{t.visas}</h2>
      <ul className="grid grid-cols-2 gap-3">
        {items.map((a) => {
          const Icon = ICON[a.key];
          const copy = t.ach[a.key];
          return (
            <li key={a.key} data-visa={a.key} data-unlocked={a.unlocked}
              className={`visa-perf ${a.unlocked ? 'bg-kem text-muc' : 'bg-giay-do-dam text-chu-phu'}`}>
              <div className={`flex h-full flex-col items-start gap-1.5 border p-3 ${a.unlocked ? 'border-do-son/50' : 'border-nau-go/20'}`}>
                <Icon className={`h-6 w-6 ${a.unlocked ? 'text-do-son' : 'text-nau-go/60'}`} strokeWidth={1.5} aria-hidden />
                <span className="font-serif text-base leading-tight">{copy.title}</span>
                <span className={`text-[11px] font-semibold uppercase tracking-wider ${a.unlocked ? 'text-do-son' : 'text-nau-go'}`}>
                  {a.unlocked ? t.unlocked : `${t.locked} · ${a.progress.done}/${a.progress.total}`}
                </span>
                {!a.unlocked && <span className="text-xs leading-snug">{format(copy.hint, { left: a.left })}</span>}
              </div>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
