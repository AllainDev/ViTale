import { useEffect, useRef, useState } from 'react';

/**
 * useTypewriter — progressive reveal cho text dài.
 *
 * V-32.8d: Chat bubble cần hiện chữ dần ra (typewriter effect) thay vì cả một
 * lần, để user cảm thấy chatbot đang "gõ". Trước đây React render full content
 * ngay khi SSE delta tới — dù MiniMax stream BPE-token nhỏ, số token cũng
 * dồn lại trong 1-2s ⇒ user chỉ thấy "pop in" thay vì đánh máy.
 *
 * <para>Hai chế độ:
 * <list type="bullet">
 *   <item><b>active=true</b> (đang stream): reveal từng ký tự qua
 *         <c>requestAnimationFrame</c>, mỗi frame ~3 chars (≈30ms / frame).</item>
 *   <item><b>active=false</b> (đã xong): hiện full ngay lập tức.</item>
 * </list></para>
 *
 * <para>Edge case: khi <c>corrected_content</c> event thay thế text bằng bản
 * segmenter đã sửa (thường NGẮN hơn bản thô), hook reset reveal về 0 để user
 * thấy lại typewriter từ đầu với text mới (thường <100ms).</para>
 *
 * @param text Full text cần hiển thị (đã stream xong hoặc đang stream).
 * @param active True nếu đang stream; false khi đã finalize.
 * @param charsPerFrame Số ký tự reveal mỗi animation frame (mặc định 3).
 */
export function useTypewriter(
  text: string,
  active: boolean,
  charsPerFrame = 3,
): string {
  const [revealedLen, setRevealedLen] = useState(0);
  const prevLenRef = useRef(0);
  const rafRef = useRef<number | null>(null);

  useEffect(() => {
    const newLen = text.length;
    const prevLen = prevLenRef.current;

    if (newLen < prevLen - 2) {
      // Shrink detected: corrected_content replaced text → reset reveal.
      setRevealedLen(0);
    } else if (!active && newLen > revealedLen) {
      // Stream done + we haven't revealed everything yet → snap to full.
      setRevealedLen(newLen);
    }
    prevLenRef.current = newLen;
  }, [text, active, revealedLen]);

  useEffect(() => {
    if (!active) {
      // Stream ended — show full text immediately on next paint.
      setRevealedLen(text.length);
      if (rafRef.current !== null) cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
      return;
    }

    let cancelled = false;

    const tick = () => {
      if (cancelled) return;
      setRevealedLen((prev) => {
        const target = text.length;
        if (prev >= target) return prev;
        return Math.min(target, prev + charsPerFrame);
      });
      if (revealedLen < text.length) {
        rafRef.current = requestAnimationFrame(tick);
      }
    };

    if (revealedLen < text.length) {
      rafRef.current = requestAnimationFrame(tick);
    }

    return () => {
      cancelled = true;
      if (rafRef.current !== null) {
        cancelAnimationFrame(rafRef.current);
        rafRef.current = null;
      }
    };
  }, [active, text, revealedLen, charsPerFrame]);

  return text.slice(0, revealedLen);
}
