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
 * <para>Hai chế độ:
 * <list type="number">
 *   <item><b>active=true</b> (đang stream): RAF loop đọc <c>text.length</c> qua ref
 *         (không retrigger effect), reveal từng batch <c>charsPerFrame</c> chars. Loop
 *         KHÔNG bị cancel khi text đổi — chỉ chỉnh target length.</item>
 *   <item><b>active=false</b> (đã xong): snap to full ngay.</item>
 * </list></para>
 *
 * <para>Edge case: corrected_content event thay thế text bằng bản segmenter đã sửa
 * (thường NGẮN hơn bản thô). Hook so sánh <c>text.length</c> giảm &gt; 2 chars → reset
 * reveal về 0. User thấy lại typewriter từ đầu với text mới (thường &lt;100ms).</para>
 *
 * @param text Full text cần hiển thị (đã stream xong hoặc đang stream).
 * @param active True nếu đang stream; false khi đã finalize.
 * @param charsPerFrame Số ký tự reveal mỗi animation frame (mặc định 3, ~180 chars/sec @60fps).
 */
export function useTypewriter(
  text: string,
  active: boolean,
  charsPerFrame = 3,
): string {
  const [revealedLen, setRevealedLen] = useState(0);
  const textLenRef = useRef(text.length);
  const rafRef = useRef<number | null>(null);

  // V-32.12a: update text length via ref WITHOUT retriggering RAF effect.
  // The race fix: previously `text` was in the RAF-deps list, so each SSE
  // delta cancelled the RAF and scheduled a new one — RAF never had time
  // to tick before the next delta. Now: text length lives in a ref; RAF
  // reads it via closure on every tick.
  useEffect(() => {
    const newLen = text.length;
    const prevLen = textLenRef.current;

    // V-32.12a: corrected_content (shrink) → reset reveal so user sees typewriter again.
    if (active && newLen < prevLen - 2) {
      setRevealedLen(0);
    }
    textLenRef.current = newLen;
  }, [text, active]);

  // V-32.12a: only [active, charsPerFrame] in RAF deps. NO `text`, NO `revealedLen`.
  // This way SSE deltas don't kill the RAF loop.
  useEffect(() => {
    if (!active) {
      // Stream done — snap to full text on next paint.
      setRevealedLen(textLenRef.current);
      if (rafRef.current !== null) {
        cancelAnimationFrame(rafRef.current);
        rafRef.current = null;
      }
      return;
    }

    let cancelled = false;
    const tick = () => {
      if (cancelled) return;
      setRevealedLen((prev) => {
        const target = textLenRef.current;
        if (prev >= target) return prev;
        return Math.min(target, prev + charsPerFrame);
      });
      // Schedule unconditionally; cleanup handles abort if needed.
      rafRef.current = requestAnimationFrame(tick);
    };
    rafRef.current = requestAnimationFrame(tick);

    return () => {
      cancelled = true;
      if (rafRef.current !== null) {
        cancelAnimationFrame(rafRef.current);
        rafRef.current = null;
      }
    };
  }, [active, charsPerFrame]);

  return text.slice(0, revealedLen);
}
