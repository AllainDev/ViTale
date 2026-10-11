import { useEffect, useRef, useState } from 'react';

/**
 * useTypewriter — progressive reveal cho text dài.
 *
 * V-32.8d: Chat bubble cần hiện chữ dần ra (typewriter effect) thay vì cả một
 * lần, để user cảm thấy chatbot đang "gõ". React render full content ngay khi
 * SSE delta tới — dù MiniMax stream BPE-token nhỏ, số token cũng dồn lại
 * trong 1-2s ⇒ user chỉ thấy "pop in" thay vì đánh máy.
 *
 * <para><b>V-32.12a fix</b>: race-condition NGUYÊN NHÂN chính gây "all-at-once"
 * trên LLM streaming chat (không phải accessory quick-answer): hook trước có
 * useEffect deps <c>[active, text, revealedLen, charsPerFrame]</c> — mỗi lần
 * text đổi (SSE delta cách nhau ~10-50ms khi MiniMax stream nhanh) thì cả
 * effect re-run, cancelAnimationFrame RAF cũ trước khi tick kịp fired.
 * revealedLen bị kẹt gần 0 trong suốt stream → done event snap full → user
 * thấy cả câu trả lời xuất hiện một lúc.</para>
 *
 * <para>Gõ chữ cho MỌI câu trả lời mới:
 * <list type="number">
 *   <item>Bubble mount khi <c>animate=true</c> (vừa gửi câu hỏi) ⇒ gõ dần, và gõ TIẾP đến hết
 *         kể cả khi stream đã xong. Trước đây <c>done</c> làm snap ra cả đoạn ⇒ câu trả lời
 *         ngắn/nhanh (quota, từ chối, KB nhanh) hiện một lúc.</item>
 *   <item>Bubble mount khi <c>animate=false</c> (lịch sử) ⇒ hiện ngay.</item>
 *   <item>Tốc độ tính theo THỜI GIAN, không theo frame: trước đây 3 ký tự/frame ⇒ màn 165Hz
 *         ~500 ký tự/giây, gần như hiện tức thì. Còn tồn nhiều thì tăng tốc để xả trong ~2s.</item>
 *   <item>corrected_content ngắn hơn phần đã hiện ⇒ kẹp lại, không gõ lại từ đầu.</item>
 * </list></para>
 *
 * @param text Full text cần hiển thị (đã stream xong hoặc đang stream).
 * @param animate Chỉ đọc lúc mount: true nếu bubble sinh ra cho câu hỏi vừa gửi.
 * @param charsPerSecond Tốc độ gõ tối thiểu.
 */
export function useTypewriter(
  text: string,
  animate: boolean,
  charsPerSecond = 60,
): string {
  const [animated] = useState(animate);
  const [revealedLen, setRevealedLen] = useState(animated ? 0 : text.length);
  const targetRef = useRef(text.length);
  const posRef = useRef(animated ? 0 : text.length);
  const rafRef = useRef<number | null>(null);

  useEffect(() => {
    targetRef.current = text.length;
    if (!animated || posRef.current > text.length) {
      posRef.current = text.length;
      setRevealedLen(text.length);
      return;
    }
    // V-32.12a: loop đang chạy thì chỉ cập nhật target, KHÔNG cancel (delta SSE tới liên tục).
    if (rafRef.current !== null || posRef.current >= text.length) return;

    let last = performance.now();
    const tick = (now: number) => {
      const backlog = targetRef.current - posRef.current;
      const speed = Math.max(charsPerSecond, backlog / 2);
      posRef.current = Math.min(targetRef.current, posRef.current + (speed * Math.max(0, now - last)) / 1000);
      last = now;
      setRevealedLen(Math.floor(posRef.current));
      rafRef.current = posRef.current < targetRef.current ? requestAnimationFrame(tick) : null;
    };
    rafRef.current = requestAnimationFrame(tick);
  }, [text, animated, charsPerSecond]);

  useEffect(() => () => {
    if (rafRef.current !== null) cancelAnimationFrame(rafRef.current);
    rafRef.current = null;
  }, []);

  return text.slice(0, revealedLen);
}
