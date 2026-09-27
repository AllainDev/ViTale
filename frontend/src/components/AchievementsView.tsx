'use client';
import { tr, format } from '../lib/i18n';
import { GamificationStatus } from '../lib/api';
import type { Translations } from '../lib/i18n';
import { Trophy, Star, Medal, MapPin, Zap, ScanBarcode } from 'lucide-react';
import { useLanguage } from '../context/LanguageContext';

interface AchievementsViewProps {
  status: GamificationStatus;
  dict: Translations;
}

// Tên + mô tả huy hiệu nằm trong locales (achievements.badge*); ở đây chỉ giữ điều kiện đạt.
type BadgeKey = 'Apprentice' | 'Explorer' | 'Master' | 'Wanderer' | 'Collector';
const ALL_BADGES: { id: string; key: BadgeKey; icon: string; levelReq?: number; stampsReq?: number }[] = [
  { id: 'apprentice', key: 'Apprentice', icon: '🌱', levelReq: 5 },
  { id: 'explorer', key: 'Explorer', icon: '🧭', levelReq: 10 },
  { id: 'master', key: 'Master', icon: '👑', levelReq: 20 },
  { id: 'hanoi_wanderer', key: 'Wanderer', icon: '🏛️', stampsReq: 5 },
  { id: 'doll_collector', key: 'Collector', icon: '🎎', stampsReq: 3 },
];

export default function AchievementsView({ status, dict }: AchievementsViewProps) {
  const { language } = useLanguage();
  const xpPercent = Math.min(100, Math.round((status.totalXp / status.nextLevelXp) * 100)) || 0;
  const ta = tr(language).achievements;

  return (
    <div className="w-full max-w-5xl mx-auto p-4 md:p-8 animate-fadeIn">
      {/* HEADER */}
      <div className="mb-10 text-center relative z-10">
        <h2 className="text-3xl md:text-4xl font-serif font-extrabold text-transparent bg-clip-text bg-gradient-to-r from-amber-600 to-orange-600 mb-3 drop-shadow-sm">
          {ta.title}
        </h2>
        <p className="text-stone-500 font-medium text-base md:text-lg max-w-xl mx-auto">
          {ta.subtitle}
        </p>
      </div>

      {/* LEVELING CARD */}
      <div className="bg-white rounded-3xl p-6 md:p-8 shadow-xl shadow-stone-200/50 border border-stone-100 mb-8 relative overflow-hidden">
        <div className="absolute -top-20 -right-20 w-64 h-64 bg-amber-50 rounded-full blur-3xl opacity-60 pointer-events-none" />
        
        <div className="flex flex-col md:flex-row items-center gap-8 relative z-10">
          <div className="flex-shrink-0 w-32 h-32 rounded-full bg-gradient-to-br from-amber-100 to-orange-100 border-4 border-white shadow-lg flex items-center justify-center relative">
            <span className="text-5xl">🏆</span>
            <div className="absolute -bottom-3 bg-stone-900 text-white text-sm font-bold px-4 py-1 rounded-full shadow-md">
              {ta.levelUpper} {status.currentLevel}
            </div>
          </div>

          <div className="flex-1 w-full text-center md:text-left">
            <h3 className="text-2xl font-bold text-stone-800 mb-2">{ta.rankIntern}</h3>
            <p className="text-stone-500 mb-6 text-sm">{ta.keepExploring}</p>

            <div className="mb-2 flex justify-between text-sm font-bold text-stone-700">
              <span>{status.totalXp.toLocaleString()} XP</span>
              <span className="text-amber-600">{status.nextLevelXp.toLocaleString()} XP</span>
            </div>
            <div className="w-full h-4 bg-stone-100 rounded-full overflow-hidden shadow-inner">
              <div 
                className="h-full bg-gradient-to-r from-amber-400 to-orange-500 rounded-full transition-all duration-1000 ease-out relative"
                style={{ width: `${xpPercent}%` }}
              >
                <div className="absolute inset-0 bg-white/20 animate-pulse" />
              </div>
            </div>
            <div className="text-right mt-2 text-xs text-stone-400 font-medium">
              {format(ta.xpToNextLevel, { xp: Math.max(0, status.nextLevelXp - status.totalXp).toLocaleString(), level: status.currentLevel + 1 })}
            </div>
          </div>
        </div>
      </div>

      {/* STATS GRID */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mb-10">
        <StatCard icon={<Zap className="w-5 h-5 text-amber-500" />} label={ta.statDolls} value={status.ownedDolls.length.toString()} />
        <StatCard icon={<MapPin className="w-5 h-5 text-emerald-500" />} label={ta.statPlaces} value={status.stampsUnlocked.toString()} />
        <StatCard icon={<Medal className="w-5 h-5 text-blue-500" />} label={ta.statBadges} value={status.badgesEarned.toString()} />
      </div>

      {/* BADGES SECTION */}
      <div>
        <h3 className="text-2xl font-serif font-bold text-stone-800 mb-6 flex items-center gap-3">
          <Trophy className="w-6 h-6 text-amber-500" />
          {ta.badgeCollection}
        </h3>
        
        <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-5 gap-4">
          {ALL_BADGES.map(badge => {
            // Determine if badge is unlocked based on current stats
            const isUnlocked = 
              (badge.levelReq && status.currentLevel >= badge.levelReq) ||
              (badge.stampsReq && status.stampsUnlocked >= badge.stampsReq);

            return (
              <div 
                key={badge.id}
                className={`relative p-5 rounded-2xl flex flex-col items-center text-center transition-all duration-300 ${
                  isUnlocked 
                    ? 'bg-gradient-to-b from-amber-50 to-white border border-amber-200 shadow-md hover:-translate-y-1' 
                    : 'bg-stone-50 border border-stone-200 opacity-60 grayscale'
                }`}
              >
                <div className={`text-4xl mb-3 drop-shadow-md ${isUnlocked ? 'scale-110' : ''} transition-transform`}>
                  {badge.icon}
                </div>
                <h4 className={`font-bold text-sm mb-1 ${isUnlocked ? 'text-stone-800' : 'text-stone-500'}`}>
                  {ta[`badge${badge.key}Title` as const]}
                </h4>
                <p className="text-xs text-stone-500 font-medium">{ta[`badge${badge.key}Desc` as const]}</p>
                
                {isUnlocked && (
                  <div className="absolute -top-2 -right-2 bg-emerald-500 text-white rounded-full p-1 border-2 border-white shadow-sm">
                    <svg className="w-3 h-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={3} d="M5 13l4 4L19 7" />
                    </svg>
                  </div>
                )}
              </div>
            );
          })}
        </div>
      </div>

      {/* DOLL COLLECTION SECTION — minimal: just the photo and region label.
          No SKU, no "Activated" text, no date (per design feedback). */}
      <div className="mt-12">
        <h3 className="text-2xl font-serif font-bold text-stone-800 mb-6 flex items-center gap-3">
          <span className="text-3xl">🎎</span>
          {ta.dollCollection}
        </h3>
        
        {(!status.ownedDolls || status.ownedDolls.length === 0) ? (
          <div className="bg-stone-50 border-2 border-dashed border-stone-200 rounded-3xl p-10 text-center flex flex-col items-center justify-center">
            <div className="w-20 h-20 bg-white rounded-full flex items-center justify-center shadow-sm mb-4 border border-stone-100">
              <ScanBarcode className="w-10 h-10 text-stone-400" />
            </div>
            <h4 className="text-lg font-bold text-stone-700 mb-2">
              {ta.noDollsYet}
            </h4>
            <p className="text-stone-500 max-w-md mx-auto text-sm">
              {ta.noDollsHint}
            </p>
          </div>
        ) : (
          <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-6">
            {status.ownedDolls.map(doll => (
                <div key={doll.id} className="bg-white rounded-3xl p-4 border border-stone-100 shadow-md hover:shadow-xl hover:-translate-y-1 transition-all duration-300 flex flex-col items-center text-center group">
                  <div className="w-full aspect-square rounded-2xl bg-gradient-to-br from-amber-50 to-orange-50 mb-3 flex items-center justify-center relative overflow-hidden group-hover:scale-105 transition-transform duration-300">
                    {doll.imageUrl
                      ? <img src={doll.imageUrl} alt={doll.region} className="w-full h-full object-cover" />
                      : (
                        // Visual fallback while we wait for admin to upload a photo:
                        // a gradient card with the region code as a watermark so
                        // users still see something more meaningful than a 404.
                        <div className="w-full h-full flex flex-col items-center justify-center bg-gradient-to-br from-amber-100 via-orange-100 to-rose-100">
                          <span className="text-5xl drop-shadow-xl mb-1">🎎</span>
                          <span className="text-[10px] font-bold uppercase tracking-widest text-amber-800/80 px-2 py-0.5 rounded-full bg-white/70">
                            {doll.region}
                          </span>
                        </div>
                      )}
                    <div className="absolute inset-0 bg-gradient-to-t from-black/20 to-transparent pointer-events-none" />
                  </div>
                  <h4 className="font-serif font-bold text-stone-800 text-sm line-clamp-1">
                    {format(ta.dollOfRegion, { region: doll.region })}
                  </h4>
                </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

function StatCard({ icon, label, value }: { icon: React.ReactNode, label: string, value: string }) {
  return (
    <div className="bg-white p-5 rounded-2xl border border-stone-100 shadow-sm flex flex-col items-center justify-center text-center">
      <div className="w-10 h-10 rounded-full bg-stone-50 flex items-center justify-center mb-2">
        {icon}
      </div>
      <div className="text-2xl font-bold text-stone-800 mb-1">{value}</div>
      <div className="text-xs font-medium text-stone-500 uppercase tracking-wider">{label}</div>
    </div>
  );
}
