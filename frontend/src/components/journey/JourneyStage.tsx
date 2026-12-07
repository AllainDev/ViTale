'use client';

import { forwardRef, useCallback, useImperativeHandle, useRef, useState } from 'react';
import { format, type Translations } from '../../lib/i18n';
import { Landscape } from './Landscape';
import { PROP_SCENES } from './JourneyProps';
import { SCENES, SCENE_COUNT, bandPath, ridgePath, scenesFor, type SceneDef } from './journeyScenes';
import { EASE_LAND, ScrollTrigger, driftElement, floatElement, gsap, swayElement, useGSAP } from './motion';
import { usePrefersReducedMotion } from './ui';

/**
 * Hero + "Đi qua Việt Nam bằng cách cuộn" — phần chữ ký của trang chủ.
 * Một sân khấu SVG được ghim (ScrollTrigger pin + scrub); mỗi đoạn cuộn biến
 * phong cảnh hiện tại thành phong cảnh kế tiếp bằng nội suy path (núi → đá vôi →
 * đảo → biển → sông), đổi ánh sáng trời, đưa vật thể lên/xuống và dời thuyền.
 * Giảm chuyển động: hiện 8 cảnh tĩnh xếp dọc (JourneyStatic).
 */

/** Nhịp thời gian (đơn vị timeline): mỗi cảnh dừng HOLD, chuyển cảnh TRANS. */
const HOLD = 0.8;
const TRANS = 1;
const SEG = HOLD + TRANS;
const TOTAL = SCENE_COUNT * HOLD + (SCENE_COUNT - 1) * TRANS;
const sceneCenter = (i: number) => (i === 0 ? 0 : i === SCENE_COUNT - 1 ? TOTAL : i * SEG + HOLD / 2);

export interface JourneyStageHandle {
  scrollToScene: (i: number) => void;
}

interface Props {
  t: Translations;
  /** Bản đêm (chế độ tối) — JourneyLanding gắn lại sân khấu khi đổi chế độ. */
  night?: boolean;
  /** Dựng lại do người dùng đổi sáng/tối giữa trang ⇒ giữ vị trí cuộn, không chạy lại hoạt ảnh mở trang. */
  keepScroll?: boolean;
}

/** Phím cuộn trang — bị chặn trong lúc hoạt ảnh mở trang đang chạy. */
const SCROLL_KEYS = new Set([' ', 'PageDown', 'PageUp', 'ArrowDown', 'ArrowUp', 'Home', 'End']);

type SceneKey = keyof Translations['journey']['scenes'];

export const JourneyStage = forwardRef<JourneyStageHandle, Props>(function JourneyStage({ t, night = false, keepScroll = false }, ref) {
  const reduced = usePrefersReducedMotion();
  const j = t.journey;
  const root = useRef<HTMLElement>(null);
  const pin = useRef<HTMLDivElement>(null);
  const svg = useRef<SVGSVGElement>(null);
  const bar = useRef<HTMLDivElement>(null);
  const trigger = useRef<ScrollTrigger | null>(null);
  const [active, setActive] = useState(0);
  const activeRef = useRef(0);

  const scrollToScene = useCallback(
    (i: number) => {
      const st = trigger.current;
      if (st) {
        window.scrollTo({ top: st.start + (st.end - st.start) * (sceneCenter(i) / TOTAL) + 2, behavior: 'smooth' });
      } else {
        document.getElementById(`jn-scene-${i}`)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
    },
    [],
  );
  useImperativeHandle(ref, () => ({ scrollToScene }), [scrollToScene]);

  useGSAP(
    () => {
      if (reduced || !svg.current || !pin.current) return;
      // Vào trang chủ luôn bắt đầu từ đầu trang (cảnh 01 có chữ + hoạt ảnh mở trang).
      // Không để trình duyệt khôi phục vị trí cuộn cũ — đó là lý do có lúc vừa vào đã thấy
      // cảnh ruộng bậc thang trống chữ.
      const prevRestoration = history.scrollRestoration;
      history.scrollRestoration = 'manual';
      if (!keepScroll) window.scrollTo(0, 0);
      const s = svg.current;
      const q = <T extends Element = SVGElement>(sel: string) => s.querySelector(sel) as T | null;
      const qa = (sel: string) => Array.from(s.querySelectorAll(sel));
      const L = {
        far: q('[data-l="far"]'),
        mid: q('[data-l="mid"]'),
        near: q('[data-l="near"]'),
        water: q('[data-l="water"]'),
        sheen: q('[data-l="waterSheen"]'),
        skyTop: q('[data-l="skyTop"]'),
        skyBottom: q('[data-l="skyBottom"]'),
        sunDisc: q('[data-l="sunDisc"]'),
        sunGlow: q('[data-l="sunGlow"]'),
        sunRing: q('[data-l="sunRing"]'),
        mist: q('[data-l="mist"]'),
        mistFront: q('[data-l="mistFront"]'),
        reveal: q('[data-l="revealRect"]'),
        birds: q('[data-l="birds"]'),
        birdsMove: q('[data-l="birds"] [data-move]'),
      };
      const P: Record<string, SVGElement | null> = {};
      for (const name of Object.keys(PROP_SCENES)) P[name] = q(`[data-prop="${name}"]`);
      const move = (name: string) => q(`[data-prop="${name}"] [data-move]`);

      const rootEl = root.current!;
      const heroLines = rootEl.querySelectorAll('[data-hero-line]');
      const heroItems = rootEl.querySelectorAll('[data-hero-item]');
      // Khối hero (và chỉ báo cuộn): ẩn/hiện CHỈ do timeline cuộn quyết định; phần chữ bên trong
      // do hoạt ảnh mở trang điều khiển — tách hai lớp để tải lại giữa trang không bị chữ hero đè lên cảnh khác.
      const heroBoxes = rootEl.querySelectorAll('[data-hero]');
      const captions = new Map<number, HTMLElement>();
      rootEl.querySelectorAll<HTMLElement>('[data-caption]').forEach((el) => captions.set(Number(el.dataset.caption), el));

      const mm = gsap.matchMedia();
      mm.add({ desktop: '(min-width: 768px)', mobile: '(max-width: 767px)' }, (ctx) => {
        const mobile = !!ctx.conditions?.mobile;

        /* 1. Mở trang: giấy → mặt trời → núi hiện qua mặt nạ → ruộng trượt vào → chim → chữ từng dòng → CTA */
        const intro = gsap.timeline({ defaults: { ease: 'power3.out' } });
        intro
          .from(pin.current, { autoAlpha: 0, duration: 0.9, ease: 'power1.out' })
          .from([L.sunGlow, L.sunDisc, L.sunRing], { scale: 0.55, opacity: 0, transformOrigin: '50% 50%', duration: 1.8, ease: 'sine.out', stagger: 0.1 }, 0.2)
          .fromTo(L.reveal, { attr: { y: 1000 } }, { attr: { y: 0 }, duration: 2, ease: 'power2.inOut' }, 0.35)
          .from([L.near, P.terraces], { y: 110, duration: 1.7 }, 0.8)
          .from(P.rice, { y: 140, duration: 1.5 }, 1)
          .from(L.birds, { x: -260, opacity: 0, duration: 2.6, ease: 'sine.out' }, 1.1)
          .from(heroLines, { yPercent: 115, duration: 1.2, stagger: 0.14 }, 1.2)
          .from(heroItems, { y: 20, opacity: 0, duration: 1, stagger: 0.12 }, 1.55);
        // Đổi sáng/tối giữa chừng: hiện ngay khung cuối, không diễn lại màn mở trang.
        if (keepScroll) intro.progress(1);

        // Khoá cuộn trong lúc mở trang (chỉ khi đang ở đầu trang) — tránh người xem lướt đi
        // giữa chừng làm chữ hero biến mất trước khi kịp hiện. Chặn sự kiện thay vì overflow:hidden
        // để thanh cuộn không biến mất gây giật bố cục.
        let unlockScroll = () => {};
        if (window.scrollY < 4) {
          const block = (e: Event) => e.preventDefault();
          const blockKeys = (e: KeyboardEvent) => {
            if (SCROLL_KEYS.has(e.key) && !(e.target as HTMLElement | null)?.closest('input, textarea, select, [contenteditable]')) e.preventDefault();
          };
          const opts: AddEventListenerOptions = { passive: false };
          window.addEventListener('wheel', block, opts);
          window.addEventListener('touchmove', block, opts);
          window.addEventListener('keydown', blockKeys);
          const safety = window.setTimeout(() => unlockScroll(), 4500);
          unlockScroll = () => {
            window.clearTimeout(safety);
            window.removeEventListener('wheel', block);
            window.removeEventListener('touchmove', block);
            window.removeEventListener('keydown', blockKeys);
            unlockScroll = () => {};
          };
          // Mở khoá khi chữ và nút CTA đã hiện (không cần đợi chim bay xong)
          intro.call(() => unlockScroll(), undefined, Math.min(intro.duration(), 2.9));
        }

        /* 2. Nhịp sống tĩnh lặng: gió, nước, sương, đèn lồng */
        const idle: gsap.core.Tween[] = [
          floatElement(qa('[data-float]'), { y: mobile ? 4 : 7 }),
          gsap.to(L.birds, { y: -10, duration: 3.2, ease: 'sine.inOut', yoyo: true, repeat: -1 }),
          gsap.to(L.sheen, { opacity: 0.55, duration: 4, ease: 'sine.inOut', yoyo: true, repeat: -1 }),
        ];
        if (!mobile) idle.push(driftElement(qa('[data-drift]')), swayElement(qa('[data-sway]')));
        // Ra khỏi sân khấu thì dừng các chuyển động nền để không vẽ lại SVG vô ích
        ScrollTrigger.create({
          trigger: rootEl,
          start: 'top bottom',
          end: 'bottom top',
          onToggle: (self) => idle.forEach((tw) => (self.isActive ? tw.resume() : tw.pause())),
        });

        /* 3. Hành trình cuộn */
        gsap.set(heroBoxes, { autoAlpha: 1, y: 0 });
        const tl = gsap.timeline({
          defaults: { ease: 'none' },
          scrollTrigger: {
            trigger: pin.current,
            start: 'top top',
            end: () => `+=${window.innerHeight * (mobile ? 7 : 9)}`,
            pin: true,
            scrub: mobile ? 0.6 : 1.1,
            anticipatePin: 1,
            onUpdate: (self) => {
              if (bar.current) bar.current.style.transform = `scaleX(${self.progress})`;
              const time = self.progress * TOTAL;
              const idx = Math.max(0, Math.min(SCENE_COUNT - 1, Math.floor((time - HOLD - TRANS / 2) / SEG) + 1));
              if (idx !== activeRef.current) {
                activeRef.current = idx;
                setActive(idx);
                // Cảnh trời tối (Hội An): header trong suốt đổi chữ sang màu kem cho dễ đọc
                document.documentElement.toggleAttribute('data-jn-dark', !!SCENES[idx].darkSky);
              }
            },
          },
        });
        trigger.current = tl.scrollTrigger ?? null;
        // Font web tải xong có thể đổi chiều cao chữ → đo lại vị trí ghim
        document.fonts?.ready.then(() => ScrollTrigger.refresh());
        const HIDDEN_BELOW = { autoAlpha: 0, y: 44, clipPath: 'inset(100% 0% 0% 0%)' };
        const SHOWN = { autoAlpha: 1, y: 0, clipPath: 'inset(0% 0% 0% 0%)' };
        const HIDDEN_ABOVE = { autoAlpha: 0, y: -32, clipPath: 'inset(0% 0% 100% 0%)' };
        gsap.set([...captions.values()], HIDDEN_BELOW);
        tl.set({}, {}, TOTAL);

        // Chữ hero ở yên suốt cảnh 01 và chỉ rời đi TRONG LÚC phong cảnh đang biến sang cảnh 02
        // (hoà tan chéo với chú thích cảnh 02) — không bao giờ có cảnh ruộng bậc thang trống chữ.
        // Cuộn ngược lên đầu thì chữ quay lại đầy đủ.
        // Đặt trạng thái "đang hiện" TRƯỚC rồi dùng .to(): giá trị đầu được ghi là hiện, nên ở đầu trang
        // (tiến độ 0) chữ luôn hiện — kể cả khi ScrollTrigger đo lại/nhảy tiến độ lúc khởi tạo.
        // (fromTo + immediateRender:false trước đây có thể ghi nhận trạng thái ẩn → vào trang không thấy chữ.)
        tl.to(heroBoxes, { autoAlpha: 0, y: -48, duration: TRANS * 0.45, ease: 'power1.in' }, HOLD + TRANS * 0.15);

        for (let i = 0; i < SCENE_COUNT - 1; i++) {
          morphLandscape(tl, L, scenesFor(night)[i + 1], i * SEG + HOLD, mobile);

          const t0 = i * SEG + HOLD;
          // Vật thể: rời cảnh cũ, lên cảnh mới
          for (const [name, scenes] of Object.entries(PROP_SCENES)) {
            const el = P[name];
            if (!el) continue;
            const inA = scenes.includes(i);
            const inB = scenes.includes(i + 1);
            if (inA && !inB && name !== 'terraces') {
              tl.to(el, { opacity: 0, y: '+=46', duration: TRANS * 0.55, ease: 'power1.in' }, t0);
            }
            if (!inA && inB) {
              tl.fromTo(el, { opacity: 0, y: 60 }, { opacity: 1, y: 0, duration: TRANS * 0.6, ease: 'power2.out', immediateRender: false }, t0 + TRANS * 0.4);
            }
          }
          // Chú thích cảnh: mặt nạ trượt
          const out = captions.get(i);
          const into = captions.get(i + 1);
          if (out) tl.fromTo(out, SHOWN, { ...HIDDEN_ABOVE, duration: TRANS * 0.4, ease: 'power2.in', immediateRender: false }, t0);
          if (into) tl.fromTo(into, HIDDEN_BELOW, { ...SHOWN, duration: TRANS * 0.45, ease: 'power2.out', immediateRender: false }, t0 + TRANS * 0.55);
        }

        // 01 → 02: ruộng bậc thang giãn ngang, dẹt xuống; sương tan
        tl.to(P.terraces, { scaleX: 1.8, scaleY: 0.4, transformOrigin: '50% 100%', opacity: 0, duration: TRANS * 0.75, ease: 'power1.in' }, HOLD);
        tl.to([L.mist, L.mistFront], { x: 320, duration: TRANS, ease: EASE_LAND }, HOLD);

        // Thuyền và chim đi theo hành trình
        tl.fromTo(move('sampan'), { x: -260 }, { x: 640, duration: 2 * TRANS + HOLD }, HOLD);
        tl.fromTo(move('junk'), { x: 120 }, { x: -220, duration: 2 * TRANS + HOLD }, SEG + HOLD);
        tl.fromTo(move('hueBoat'), { x: 160 }, { x: -260, duration: 2 * TRANS + HOLD }, 2 * SEG + HOLD);
        tl.fromTo(move('floatLights'), { x: -60 }, { x: 140, duration: 2 * TRANS + HOLD }, 3 * SEG + HOLD);
        tl.fromTo(move('fishing'), { x: -90 }, { x: 180, duration: 2 * TRANS + HOLD }, 4 * SEG + HOLD);
        tl.fromTo(move('market'), { x: 160 }, { x: -160, duration: 2 * TRANS + HOLD }, 5 * SEG + HOLD);
        tl.to(L.birdsMove, { x: 760, duration: TOTAL }, 0);

        // Hội An: trời chuyển chạng vạng trong lúc chuyển cảnh, rồi đèn lồng thắp lần lượt
        const hoian = 4;
        const lanterns = qa('[data-prop="hangLanterns"] [data-lantern], [data-prop="lanterns"] [data-lantern]');
        lanterns.sort((a, b) => Number((a as SVGElement).dataset.lantern) - Number((b as SVGElement).dataset.lantern));
        const lit = lanterns.flatMap((g) => Array.from(g.querySelectorAll('[data-lit], [data-glow]')));
        tl.to(lit, { opacity: 1, duration: 0.12, stagger: { amount: HOLD + TRANS * 0.3, ease: 'power2.in' } }, hoian * SEG - TRANS * 0.25);
        tl.to(qa('[data-window]'), { opacity: 0.9, duration: 0.3, stagger: 0.02 }, hoian * SEG);
        // 05 → 06: phố lùi xa, ánh đèn trên nước tan thành nắng
        tl.to(P.hoian, { x: -180, duration: TRANS * 0.6, ease: 'power1.in' }, hoian * SEG + HOLD);

        return () => {
          unlockScroll();
          document.documentElement.removeAttribute('data-jn-dark');
        };
      });
      return () => {
        history.scrollRestoration = prevRestoration;
      };
    },
    { scope: root, dependencies: [reduced, keepScroll], revertOnUpdate: true },
  );

  if (reduced) return <JourneyStatic t={t} night={night} />;

  const sceneKeys = SCENES.map((s) => s.id as SceneKey);

  return (
    <section ref={root} aria-label={j.railLabel} className="jn-stage relative">
      {/* lvh: cuộn trên điện thoại thanh địa chỉ thu lại ⇒ màn cao thêm; sân khấu 100svh bị ScrollTrigger ghim cứng px
          nên hở một dải ở đáy. Chữ/thanh neo đáy cộng (100lvh − 100svh) để lúc thanh địa chỉ còn hiện vẫn nhìn thấy. */}
      <div ref={pin} className="relative h-[100lvh] min-h-[560px] w-full overflow-hidden bg-giay-vang">
        <Landscape ref={svg} scene={0} night={night} className="absolute inset-0 h-full w-full" />
        <div className="jn-grain pointer-events-none absolute inset-0" aria-hidden="true" />

        {/* Hero — cảnh 01 */}
        <div data-hero className="absolute inset-x-0 top-[13svh] z-10 flex flex-col items-center px-5 text-center md:top-[14svh]">
          <p data-hero-item className="jn-meta text-nau-go">
            {j.eyebrow}
          </p>
          <h1 lang="vi" className="jn-display mt-3 text-muc">
            <span className="block overflow-hidden pb-[0.06em]">
              <span data-hero-line className="block">
                {j.titleScriptVi}
              </span>
            </span>
          </h1>
          <p lang="vi" className="mt-1 overflow-hidden font-hand text-[clamp(1.4rem,1rem+1.6vw,2.2rem)] leading-tight text-dat-nung">
            <span data-hero-line className="block">
              {j.heroScriptVi}
            </span>
          </p>
          <p data-hero-item className="mt-2 font-serif text-[clamp(1.05rem,0.95rem+0.4vw,1.3rem)] font-light italic leading-snug text-muc/80">
            {j.heroTranslation}
          </p>
          <p data-hero-item className="mt-4 max-w-[36ch] text-[15px] leading-relaxed text-nau-go md:text-base">
            {j.heroLead}
          </p>
        </div>
        <div data-hero className="absolute inset-x-0 bottom-[calc(100lvh-100svh+1.5rem)] z-10 text-muc/80" aria-hidden="true">
          <div data-hero-item className="flex flex-col items-center gap-2">
          <span className="jn-meta">{j.scroll}</span>
          <span className="jn-scroll-line" />
          </div>
        </div>

        {/* Chú thích các cảnh 02–07 */}
        {sceneKeys.slice(1, -1).map((key, k) => {
          const i = k + 1;
          const sc = j.scenes[key];
          const dark = !!SCENES[i].darkSky;
          return (
            <div
              key={key}
              data-caption={i}
              className={`jn-caption absolute left-5 right-5 top-[15svh] z-10 max-w-[36rem] md:left-[7vw] md:right-auto md:top-[20svh] ${
                dark ? 'jn-dark rounded-md bg-muc/35 p-5 text-kem backdrop-blur-[2px] md:p-6' : 'text-muc'
              }`}
            >
              <p className={`jn-meta ${dark ? 'text-kem/90' : 'text-nau-go'}`}>
                <span className="tabular-nums">{String(i + 1).padStart(2, '0')}</span>
                <span aria-hidden="true" className="mx-3 inline-block h-px w-8 align-middle bg-current opacity-60" />
                {sc.region}
              </p>
              <h2 className="jn-h2 mt-3">{sc.title}</h2>
              <p className={`mt-3 max-w-[40ch] text-[15px] leading-relaxed md:text-base ${dark ? 'text-kem/90' : 'text-nau-go'}`}>{sc.line}</p>
            </div>
          );
        })}

        {/* Cảnh cuối: toàn cảnh */}
        <div data-caption={SCENE_COUNT - 1} className="jn-caption absolute inset-x-0 top-[12svh] z-10 flex flex-col items-center px-5 text-center md:top-[13svh]">
          <p className="jn-meta text-nau-go">
            {String(SCENE_COUNT).padStart(2, '0')} — {j.scenes.panorama.region}
          </p>
          <p lang="vi" className="jn-display mt-3 text-muc" aria-hidden="true">
            {j.titleScriptVi}
          </p>
          <h2 lang="vi" className="mt-1 font-hand text-[clamp(1.5rem,1.1rem+1.8vw,2.5rem)] font-semibold leading-tight !text-dat-nung">
            {j.finalScriptVi}
          </h2>
          {t.journey.finalScriptVi !== j.scenes.panorama.title && (
            <p className="mt-3 font-serif text-lg font-light italic text-muc/85">{j.scenes.panorama.title}</p>
          )}
        </div>

        {/* Chỉ báo hành trình */}
        <nav aria-label={j.railLabel} className="absolute right-5 top-1/2 z-20 hidden -translate-y-1/2 lg:block xl:right-8">
          <ol className="m-0 flex list-none flex-col gap-1 p-0">
            {sceneKeys.map((key, i) => {
              const on = active === i;
              return (
                <li key={key}>
                  <button
                    type="button"
                    onClick={() => scrollToScene(i)}
                    aria-current={on ? 'step' : undefined}
                    aria-label={format(j.goToScene, { name: j.scenes[key].name })}
                    className={`jn-rail group flex min-h-9 items-center justify-end gap-3 ${SCENES[active].darkSky ? 'text-kem' : 'text-muc'}`}
                  >
                    <span className={`jn-meta whitespace-nowrap transition-all duration-500 ${on ? 'translate-x-0 opacity-100' : 'translate-x-2 opacity-0 group-hover:translate-x-0 group-hover:opacity-70 group-focus-visible:opacity-70'}`}>
                      {j.scenes[key].name}
                    </span>
                    <span className={`block h-px bg-current transition-all duration-500 ${on ? 'w-10 opacity-100' : 'w-4 opacity-40 group-hover:w-7'}`} />
                  </button>
                </li>
              );
            })}
          </ol>
        </nav>
        <p className="sr-only" aria-live="polite">
          {format(j.sceneCount, { n: active + 1, total: SCENE_COUNT })}: {j.scenes[sceneKeys[active]].name}
        </p>

        {/* Thanh tiến trình (điện thoại) */}
        <div className="absolute inset-x-0 bottom-[calc(100lvh-100svh)] z-20 h-[2px] bg-muc/10 lg:hidden" aria-hidden="true">
          <div ref={bar} className="h-full origin-left scale-x-0 bg-dat-nung" />
        </div>
      </div>
    </section>
  );
});

/** Biến hình phong cảnh sang cảnh `to` tại thời điểm `at` (các lớp lệch nhau chút để có chiều sâu). */
function morphLandscape(
  tl: gsap.core.Timeline,
  L: Record<string, Element | null>,
  to: SceneDef,
  at: number,
  mobile: boolean,
) {
  const d = TRANS;
  const ease = EASE_LAND;
  tl.to(L.skyTop, { attr: { 'stop-color': to.sky[0] }, duration: d, ease }, at);
  tl.to(L.skyBottom, { attr: { 'stop-color': to.sky[1] }, duration: d, ease }, at);
  tl.to(L.sunDisc, { attr: { cx: to.sun.cx, cy: to.sun.cy, r: to.sun.r, fill: to.sun.fill }, opacity: to.sun.opacity, duration: d, ease }, at);
  tl.to(L.sunGlow, { attr: { cx: to.sun.cx, cy: to.sun.cy, r: to.sun.r * 2.4 }, opacity: to.sun.opacity * 0.7, duration: d, ease }, at);
  tl.to(L.sunRing, { attr: { cx: to.sun.cx, cy: to.sun.cy, r: to.sun.r + 16 }, duration: d, ease }, at);
  tl.to(L.far, { attr: { d: ridgePath(to.far.ys), fill: to.far.fill }, duration: d, ease }, at);
  tl.to(L.mid, { attr: { d: ridgePath(to.mid.ys), fill: to.mid.fill }, duration: d, ease }, at + 0.05);
  tl.to([L.water, L.sheen], { attr: { d: bandPath(to.water.top, to.water.bottom) }, duration: d, ease }, at + 0.05);
  tl.to(L.water, { attr: { fill: to.water.fill }, duration: d, ease }, at + 0.05);
  tl.to(L.near, { attr: { d: ridgePath(to.near.ys), fill: to.near.fill }, duration: d, ease }, at + 0.1);
  tl.to(L.mist, { opacity: to.mist, duration: d, ease }, at);
  tl.to(L.mistFront, { opacity: to.mist * 0.6, duration: d, ease }, at);
  // Đất gần lướt qua như nhìn từ thuyền, rồi trở lại
  const sweep = mobile ? 40 : 110;
  tl.to(L.near, { x: -sweep, duration: d / 2, ease: 'sine.in' }, at).to(L.near, { x: 0, duration: d / 2, ease: 'sine.out' }, at + d / 2);
  tl.to(L.mid, { x: -sweep * 0.4, duration: d / 2, ease: 'sine.in' }, at).to(L.mid, { x: 0, duration: d / 2, ease: 'sine.out' }, at + d / 2);
}

/** Bản không chuyển động: 8 cảnh tĩnh, mỗi cảnh một khối, giữ nguyên thứ bậc nội dung. */
function JourneyStatic({ t, night = false }: Props) {
  const j = t.journey;
  const keys = SCENES.map((s) => s.id as SceneKey);
  return (
    <section aria-label={j.railLabel} className="bg-giay-vang">
      <div id="jn-scene-0" className="relative h-[92svh] min-h-[560px] overflow-hidden">
        <Landscape scene={0} night={night} className="absolute inset-0 h-full w-full" />
        <div className="relative z-10 flex flex-col items-center px-5 pt-[16svh] text-center">
          <p className="jn-meta text-nau-go">{j.eyebrow}</p>
          <h1 lang="vi" className="jn-display mt-3 text-muc">{j.titleScriptVi}</h1>
          <p lang="vi" className="font-hand text-[clamp(1.4rem,1rem+1.6vw,2.2rem)] text-dat-nung">{j.heroScriptVi}</p>
          <p className="mt-2 font-serif text-lg font-light italic text-muc/80">{j.heroTranslation}</p>
          <p className="mt-3 max-w-[36ch] text-nau-go">{j.heroLead}</p>
        </div>
      </div>
      {keys.slice(1).map((key, k) => {
        const i = k + 1;
        const sc = j.scenes[key];
        return (
          <article key={key} id={`jn-scene-${i}`} className="relative h-[80svh] min-h-[480px] overflow-hidden">
            <Landscape scene={i} lit night={night} className="absolute inset-0 h-full w-full" title={sc.name} />
            <div className={`relative z-10 m-5 max-w-[34rem] rounded-md p-5 md:m-[7vw] ${SCENES[i].darkSky ? 'jn-dark bg-muc/45 text-kem' : 'bg-kem/80 text-muc'}`}>
              <p className="jn-meta">{String(i + 1).padStart(2, '0')} — {sc.region}</p>
              <h2 className="jn-h2 mt-2">{sc.title}</h2>
              <p className="mt-2 text-base leading-relaxed">{sc.line}</p>
            </div>
          </article>
        );
      })}
    </section>
  );
}

export const journeyTiming = { HOLD, TRANS, SEG, TOTAL } as const;
