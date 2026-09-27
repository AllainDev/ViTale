'use client';

/**
 * GSAP cho trang chủ hành trình: đăng ký plugin một lần + các tiện ích chuyển động dùng lại.
 * Ngôn ngữ chuyển động (brief D9): gió = ngang nhẹ, nước = chậm liên tục, sương = rất chậm,
 * nắng = scale/độ sáng chậm, đèn lồng = trôi lơ lửng, thuyền = tuyến tính chậm.
 * Lò xo chỉ dùng cho tương tác giao diện (nút từ tính), không dùng cho phong cảnh.
 */
import gsap from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { ScrollToPlugin } from 'gsap/ScrollToPlugin';
import { Observer } from 'gsap/Observer';
import { useGSAP } from '@gsap/react';

if (typeof window !== 'undefined') {
  gsap.registerPlugin(ScrollTrigger, ScrollToPlugin, Observer, useGSAP);
}

export { gsap, ScrollTrigger, Observer, useGSAP };

export const EASE_LAND = 'sine.inOut';
export const EASE_UI = 'power3.out';

type Targets = gsap.TweenTarget;

/** Chữ hiện từng dòng: mỗi dòng nằm trong một khung overflow-hidden. */
export function revealText(lines: Targets, opts: { delay?: number; scrollTrigger?: ScrollTrigger.Vars; stagger?: number } = {}) {
  return gsap.from(lines, {
    yPercent: 110,
    duration: 1.1,
    ease: 'power3.out',
    stagger: opts.stagger ?? 0.12,
    delay: opts.delay,
    scrollTrigger: opts.scrollTrigger,
  });
}

/** Ảnh/tranh mở ra bằng mặt nạ từ dưới lên khi cuộn tới. */
export function revealImage(el: Element, trigger: Element = el) {
  return gsap.fromTo(
    el,
    { clipPath: 'inset(100% 0% 0% 0%)' },
    {
      clipPath: 'inset(0% 0% 0% 0%)',
      duration: 1.4,
      ease: 'power3.inOut',
      scrollTrigger: { trigger, start: 'top 85%', once: true },
    },
  );
}

/** Lớp trôi chậm hơn/nhanh hơn trang khi cuộn (scrub). */
export function parallaxLayer(el: Element, amount: number, trigger: Element = el) {
  return gsap.fromTo(
    el,
    { yPercent: -amount },
    { yPercent: amount, ease: 'none', scrollTrigger: { trigger, start: 'top bottom', end: 'bottom top', scrub: true } },
  );
}

/** Lơ lửng như đèn lồng / thuyền trên nước. */
export function floatElement(targets: Targets, { y = 6, duration = 2.8, stagger = 0.35 } = {}) {
  return gsap.to(targets, { y: `-=${y}`, duration, ease: 'sine.inOut', yoyo: true, repeat: -1, stagger });
}

/** Lá dừa, bông lúa đung đưa trong gió. */
export function swayElement(targets: Targets, { angle = 1.4, duration = 3.6 } = {}) {
  return gsap.to(targets, { rotation: angle, transformOrigin: '50% 100%', duration, ease: 'sine.inOut', yoyo: true, repeat: -1, stagger: 0.4 });
}

/** Sương trôi ngang rất chậm. */
export function driftElement(targets: Targets, { x = 60, duration = 11 } = {}) {
  return gsap.to(targets, { x: `+=${x}`, duration, ease: 'sine.inOut', yoyo: true, repeat: -1, stagger: 2 });
}

/** Cả khối hiện dần khi cuộn tới. */
export function fadeSection(targets: Targets, trigger: Element) {
  return gsap.from(targets, {
    y: 36,
    opacity: 0,
    duration: 1,
    ease: 'power3.out',
    stagger: 0.12,
    scrollTrigger: { trigger, start: 'top 80%', once: true },
  });
}

/**
 * Nút "từ tính": nhích theo con trỏ bằng quickTo. Chỉ bật trên máy có chuột
 * và không giảm chuyển động. Trả về hàm dọn dẹp.
 */
export function magneticButton(el: HTMLElement, strength = 0.32): () => void {
  const mm = gsap.matchMedia();
  mm.add('(hover: hover) and (pointer: fine) and (prefers-reduced-motion: no-preference)', () => {
    const xTo = gsap.quickTo(el, 'x', { duration: 0.6, ease: 'elastic.out(1, 0.5)' });
    const yTo = gsap.quickTo(el, 'y', { duration: 0.6, ease: 'elastic.out(1, 0.5)' });
    const move = (e: PointerEvent) => {
      const r = el.getBoundingClientRect();
      xTo((e.clientX - (r.left + r.width / 2)) * strength);
      yTo((e.clientY - (r.top + r.height / 2)) * strength * 1.2);
    };
    const leave = () => {
      xTo(0);
      yTo(0);
    };
    el.addEventListener('pointermove', move);
    el.addEventListener('pointerleave', leave);
    return () => {
      el.removeEventListener('pointermove', move);
      el.removeEventListener('pointerleave', leave);
      gsap.set(el, { x: 0, y: 0 });
    };
  });
  return () => mm.revert();
}
