'use client';

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import Image from 'next/image';
import { useRouter } from 'next/navigation';
import { gamificationApi, type GamificationStatus, type CheckinResult } from '../lib/api';
import { checkpointSource, destinationsApi, type ProvinceDetail, type ProvinceSummary } from '../lib/destinationsApi';
import { useLanguage } from '../context/LanguageContext';
import { useAuth } from '../context/AuthContext';
import { format, tr, type Language, type Translations } from '../lib/i18n';
import { usePrefersReducedMotion } from './journey/ui';
import { DestinationPopup } from './destinations/DestinationPopup';
import { PassportBook, type BookPage } from './passport/PassportBook';
import { PassportPage } from './passport/PassportPage';
import { StampGrid, Stitch } from './passport/StampGrid';
import { VisaStamps } from './passport/VisaStamps';
import { PassportMap } from './passport/PassportMap';
import { DefaultAvatar } from './site/AccountMenu';
import {
  buildCells, computeAchievements, passportNumber, zoneProgress, MAP_PROVINCES, ZONES,
  type ProvinceCell, type Zone,
} from './passport/achievements';

/** Sự kiện LocationTab phát khi check-in thành công ⇒ hộ chiếu tải lại và đóng dấu. */
export const CHECKIN_EVENT = 'vitale:checkin';

type Popup = { code: string; detail: ProvinceDetail | null; loading: boolean; error: boolean };


/**
 * V3-13: Hộ chiếu số dạng cuốn sổ — Bìa → Thông tin → Dấu Bắc/Trung/Nam → Thị thực.
 * Khách chưa đăng nhập: bìa + 2 trang mẫu + nút đăng nhập.
 */
export default function PassportView() {
  const { language } = useLanguage();
  const lang = language as Language;
  const { user, isAuthenticated, isLoading } = useAuth();
  const reduced = usePrefersReducedMotion();
  const router = useRouter();
  // Hành trình: /passport?province=HN&place=<slug điểm> ⇒ mở thẳng điểm đó.
  // Đọc window.location sau khi mount, không dùng useSearchParams: build tĩnh (output: export) đòi bọc <Suspense>, thiếu là build fail.
  const [deep, setDeep] = useState<{ province: string; place: string | null } | null>(null);
  const deepProvince = deep?.province ?? null;
  const deepPlace = deep?.place ?? null;
  const deepOpened = useRef(false);
  const t = tr(lang).passportBook;

  const [provinces, setProvinces] = useState<ProvinceSummary[]>([]);
  const [status, setStatus] = useState<GamificationStatus | null>(null);
  const [failed, setFailed] = useState(false);
  const [loaded, setLoaded] = useState(false);
  const [popup, setPopup] = useState<Popup | null>(null);
  const [justStamped, setJustStamped] = useState<string | null>(null);
  const [shake, setShake] = useState(0);
  const trigger = useRef<HTMLElement | null>(null);
  const scrollAtOpen = useRef(0);
  // Thành viên: MỌI điểm check-in (kể cả chưa có ảnh). Check-in xong tạo nguồn mới ⇒ bản đồ + dấu tải lại.
  const [source, setSource] = useState(checkpointSource);

  const load = useCallback(async () => {
    setFailed(false);
    try {
      const [p, s] = await Promise.all([
        // Khách chỉ xem sổ mẫu (34 ô tỉnh lấy từ MAP_PROVINCES tĩnh) ⇒ API tỉnh lỗi vẫn hiện sổ + nút đăng nhập.
        isAuthenticated ? source.provinces(lang) : destinationsApi.provinces(lang).catch(() => []),
        isAuthenticated ? gamificationApi.getStatus() : Promise.resolve(null),
      ]);
      setProvinces(p);
      setStatus(s);
    } catch {
      setFailed(true);
    }
    setLoaded(true);
  }, [lang, isAuthenticated, source]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- tải dữ liệu khi biết trạng thái đăng nhập / đổi ngôn ngữ
    if (!isLoading) void load();
  }, [isLoading, load]);

  // Check-in xong (trong popup) ⇒ tải lại dấu, đóng dấu ô tỉnh vừa đạt + rung trang.
  useEffect(() => {
    const onCheckin = async (e: Event) => {
      const id = (e as CustomEvent<CheckinResult>).detail?.checkpointId?.toLowerCase();
      const code = provinces.find((p) => p.pins.some((x) => x.id.toLowerCase() === id))?.provinceCode ?? null;
      try { setStatus(await gamificationApi.getStatus()); } catch { /* giữ dữ liệu cũ */ }
      setSource(checkpointSource());
      if (code) { setJustStamped(code); setShake((n) => n + 1); }
    };
    window.addEventListener(CHECKIN_EVENT, onCheckin);
    return () => window.removeEventListener(CHECKIN_EVENT, onCheckin);
  }, [provinces]);

  const visitedIds = useMemo(
    () => new Set(provinces.flatMap((p) => p.pins.filter((x) => x.visited).map((x) => x.id))),
    [provinces],
  );

  const names = useMemo(
    () => Object.fromEntries(MAP_PROVINCES.map((p) => [p.id, lang === 'vi' ? p.name : p.nameEn])),
    [lang],
  );

  const open = async (code: string) => {
    trigger.current = document.activeElement as HTMLElement | null;
    scrollAtOpen.current = window.scrollY;
    setPopup({ code, detail: null, loading: true, error: false });
    try {
      const detail = await (isAuthenticated ? source.province(code, lang) : destinationsApi.province(code, lang));
      setPopup((p) => (p?.code === code ? { code, detail, loading: false, error: !detail } : p));
    } catch {
      setPopup((p) => (p?.code === code ? { code, detail: null, loading: false, error: true } : p));
    }
  };

  useEffect(() => {
    if (!loaded || deepOpened.current) return;
    deepOpened.current = true;
    const q = new URLSearchParams(window.location.search);
    const province = q.get('province')?.toUpperCase();
    if (!province) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- query chỉ đọc được ở trình duyệt
    setDeep({ province, place: q.get('place') });
    void open(province);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- chỉ mở một lần khi dữ liệu đã tải
  }, [loaded]);

  // Đóng popup ⇒ trả focus + giữ nguyên chỗ đang xem (trước đây iPhone nhảy về đầu trang mỗi lần thoát 1 địa điểm).
  const close = () => {
    const y = scrollAtOpen.current;
    setPopup(null);
    trigger.current?.focus({ preventScroll: true });
    requestAnimationFrame(() => { if (Math.abs(window.scrollY - y) > 1) window.scrollTo(0, y); });
  };

  // Popup mở ⇒ khoá cuộn trang phía sau (lăn chuột trong popup chỉ cuộn danh sách).
  useEffect(() => {
    if (!popup) return;
    const prev = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    return () => { document.body.style.overflow = prev; };
  }, [popup]);

  if (isLoading || !loaded) {
    return (
      // V3-15: skeleton hình cuốn sổ thay vòng quay toàn trang
      <div role="status" aria-label={t.loading} className="mx-auto grid max-w-4xl animate-pulse gap-4 px-4 py-10 motion-reduce:animate-none md:grid-cols-2">
        {[0, 1].map((k) => (
          <div key={k} className={`aspect-[3/4] rounded-2xl bg-muc/[0.06] p-6 ${k ? 'hidden md:block' : ''}`}>
            <div className="h-4 w-1/2 rounded bg-muc/10" />
            <div className="mt-6 grid grid-cols-4 gap-3">
              {Array.from({ length: 12 }, (_, i) => <div key={i} className="aspect-square rounded-full bg-muc/[0.07]" />)}
            </div>
          </div>
        ))}
      </div>
    );
  }
  if (failed) {
    return (
      <div className="mx-auto max-w-sm py-16 text-center">
        <p className="mb-4 text-sm text-do-son">{t.loadError}</p>
        <button type="button" onClick={() => void load()} className="min-h-11 rounded-full bg-vang-non px-6 text-sm font-medium text-muc">{t.retry}</button>
      </div>
    );
  }

  const stamps = status?.stamps ?? [];
  const cells = buildCells(provinces, stamps);
  const zones = zoneProgress(cells);
  const zoneTitle: Record<Zone, string> = { north: t.north, central: t.central, south: t.south };
  const summary = [format(t.progress, { ...zones.all }), ...ZONES.map((z) => format(t.regionShort, { region: zoneTitle[z], ...zones[z] }))].join(' · ');
  const grid = (z: Zone, list: ProvinceCell[] = cells, onOpen: ((c: string) => void) | undefined = open) => (
    <StampGrid title={zoneTitle[z]} cells={list.filter((c) => c.zone === z)} progress={zoneProgress(list)[z]}
      names={names} language={lang} t={t} justStamped={justStamped} onOpen={onOpen} />
  );
  const loginHref = `/${lang}/login?returnTo=${encodeURIComponent(`/${lang}/passport`)}`;
  const loginBtn = (
    <a href={loginHref} className="inline-flex min-h-11 items-center justify-center rounded-full bg-vang-non px-6 text-sm font-medium text-muc transition-colors hover:bg-vang-lua focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen">
      {t.login}
    </a>
  );

  const cover = (holder: string) => (
    <PassportPage side="left" tone="cover">
      <div className="flex h-full flex-col items-center justify-center gap-5 text-center">
        <Image src="/brand/vitale-mark.png" alt="" width={88} height={88} className="h-20 w-20 object-contain opacity-90" />
        <p className="font-serif text-3xl tracking-[0.18em] text-vang-non md:text-4xl">{t.coverTitle}</p>
        <p className="text-sm tracking-widest text-kem/80">{t.coverSub}</p>
        <div className="mt-8 w-48 border-t border-vang-non/50 pt-3">
          <p className="text-[11px] uppercase tracking-widest text-kem/70">{t.holder}</p>
          <p className="mt-1 font-serif text-lg text-kem">{holder}</p>
        </div>
      </div>
    </PassportPage>
  );

  let pages: BookPage[];
  if (!isAuthenticated || !status) {
    // Trang mẫu: dấu giả ở Hà Nội + Huế (chỉ minh hoạ, không bấm).
    const sample = cells.map((c) => (c.code === 'HN' || c.code === 'HUE'
      ? { ...c, state: 'stamped' as const, visited: 1, total: Math.max(1, c.total), lastAt: '2026-10-01T00:00:00Z' } : c));
    pages = [
      { key: 'cover', node: cover('—') },
      {
        key: 'sample-north', node: (
          <PassportPage>
            <p className="mb-3 inline-block rounded-full bg-hong-nhat px-3 py-1 text-xs font-medium text-hong-sen">{t.sample}</p>
            {grid('north', sample, () => router.push(loginHref))}
          </PassportPage>
        ),
      },
      {
        key: 'sample-visas', node: (
          <PassportPage side="left">
            <p className="mb-3 inline-block rounded-full bg-hong-nhat px-3 py-1 text-xs font-medium text-hong-sen">{t.sample}</p>
            <VisaStamps items={computeAchievements({ stamps: [{ checkpointId: 'x', unlockedAt: '' }], ownedDolls: [], firstChatAt: '1' }, sample)} t={t} />
          </PassportPage>
        ),
      },
      {
        key: 'guest', node: (
          <PassportPage>
            <div className="flex h-full flex-col items-center justify-center gap-4 text-center">
              <h2 className="font-serif text-2xl">{t.guestTitle}</h2>
              <p className="max-w-xs text-sm text-nau-go">{t.guestDesc}</p>
              {loginBtn}
            </div>
          </PassportPage>
        ),
      },
    ];
  } else {
    const holder = user?.fullName || user?.email || '';
    const issued = status.memberSince
      ? new Date(status.memberSince).toLocaleDateString(lang === 'vi' ? 'vi-VN' : 'en-GB', { day: '2-digit', month: '2-digit', year: 'numeric' })
      : '—';
    pages = [
      { key: 'cover', node: cover(holder) },
      {
        key: 'info', node: (
          <PassportPage>
            <h2 className="mb-5 font-serif text-2xl">{t.infoTitle}</h2>
            <div className="flex gap-4">
              {user?.avatar
                // eslint-disable-next-line @next/next/no-img-element -- ảnh đại diện trên R2, khung nhỏ
                ? <img src={user.avatar} alt="" width={96} height={120} className="h-[120px] w-[96px] shrink-0 rounded-md border border-nau-go/20 bg-kem object-cover" />
                : <DefaultAvatar className="h-[120px] w-[96px] shrink-0 overflow-hidden rounded-md border border-nau-go/20" />}
              <dl className="grid min-w-0 gap-2 text-sm">
                <div><dt className="text-[11px] uppercase tracking-wider text-nau-go">{t.holder}</dt><dd className="truncate font-serif text-lg">{holder}</dd></div>
                <div><dt className="text-[11px] uppercase tracking-wider text-nau-go">{t.issued}</dt><dd>{issued}</dd></div>
                <div><dt className="text-[11px] uppercase tracking-wider text-nau-go">{t.number}</dt><dd className="font-mono tracking-widest">{user ? passportNumber(user.id) : ''}</dd></div>
              </dl>
            </div>
            <div className="mt-6"><Stitch progress={zones.all} label={summary} /></div>
            <p className="mt-2 text-xs text-nau-go" data-testid="passport-progress">{summary}</p>
            <h3 className="mb-3 mt-6 text-[11px] uppercase tracking-wider text-nau-go">{t.dolls}</h3>
            {status.ownedDolls.length === 0 ? <p className="text-sm text-nau-go">{t.noDolls}</p> : (
              <ul className="flex flex-wrap gap-3">
                {status.ownedDolls.map((d) => (
                  <li key={d.id} className="flex w-24 flex-col items-center gap-1 text-center text-xs">
                    {d.imageUrl
                      // eslint-disable-next-line @next/next/no-img-element -- ảnh búp bê R2, khung nhỏ
                      ? <img src={d.imageUrl} alt="" className="h-24 w-24 rounded-md bg-kem object-cover" />
                      : <span className="h-24 w-24 rounded-md bg-kem" />}
                    {format(t.dollOf, { region: d.region })}
                  </li>
                ))}
              </ul>
            )}
          </PassportPage>
        ),
      },
      { key: 'north', node: <PassportPage side="left">{grid('north')}</PassportPage> },
      { key: 'central', node: <PassportPage>{grid('central')}</PassportPage> },
      { key: 'south', node: <PassportPage side="left">{grid('south')}</PassportPage> },
      { key: 'visas', node: <PassportPage><VisaStamps items={computeAchievements(status, cells)} t={t} /></PassportPage> },
    ];
  }

  return (
    <div className="w-full px-4 py-6 md:px-8 md:py-10">
      <h1 className="sr-only">{tr(lang).passportView.passportTitle}</h1>
      <PassportBook pages={pages} t={t} reducedMotion={reduced} shake={shake} />
      {!isAuthenticated && <div className="mt-6 flex justify-center">{loginBtn}</div>}
      {isAuthenticated && status && (
        <section className="mx-auto mt-12 max-w-6xl" aria-labelledby="passport-map-title">
          <h2 id="passport-map-title" className="font-serif text-2xl text-muc md:text-3xl">{t.mapTitle}</h2>
          <p className="mt-2 text-sm text-nau-go">{t.mapLead}</p>
          <div className="mt-4">
            <PassportMap provinces={provinces} language={lang} t={tr(lang).journey.map as Translations['journey']['map']} onOpen={open} />
          </div>
        </section>
      )}
      {popup && (
        <div className="fixed inset-0 z-[70]">
          <div className="absolute inset-0 bg-muc/40" onClick={close} aria-hidden />
          <DestinationPopup
            key={deepPlace && popup.code === deepProvince ? (popup.detail ? 'ready' : 'loading') : undefined}
            provinceName={names[popup.code] ?? popup.code}
            detail={popup.detail}
            initialId={deepPlace && popup.code === deepProvince ? popup.detail?.destinations.find((d) => d.slug === deepPlace)?.id ?? null : null}
            loading={popup.loading}
            error={popup.error}
            language={lang}
            isAuthenticated={isAuthenticated}
            reducedMotion={reduced}
            t={tr(lang).journey.map as Translations['journey']['map']}
            visitedIds={visitedIds}
            onClose={close}
          />
        </div>
      )}
    </div>
  );
}
