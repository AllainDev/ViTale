/**
 * Dòng ảnh món do server gắn cuối câu trả lời (backend DishImages.cs):
 *   🍽 [![phở](/dishes/pho.webp "Phở — Ảnh: Andy Li, CC0, Wikimedia Commons")](https://commons.wikimedia.org/wiki/File:…)
 * Tách khỏi phần chữ để hiện thành hàng ảnh nhỏ, thay vì ảnh markdown to.
 * Không in dòng "Ảnh: tác giả, giấy phép" dưới ảnh (chủ dự án: rối mắt). Ghi công vẫn đủ theo CC BY / BY-SA:
 * bấm ảnh mở trang Wikimedia Commons của ảnh (tác giả + giấy phép), rê chuột hiện tooltip.
 */
export interface DishImage {
  name: string;
  src: string;
  caption: string;
  page: string;
}

const IMAGE_LINE = /\n*🍽[^\n]*$/;
const ITEM = /\[!\[([^\]]*)\]\((\/dishes\/[\w-]+\.webp) "([^"]*)"\)\]\((https:\/\/commons\.wikimedia\.org\/[^)\s]+)\)/g;

/** Tách dòng ảnh ở cuối. `typing` = chữ còn đang gõ dở ⇒ ẩn luôn dòng ảnh đang hiện dở (không lộ markdown thô). */
export function splitDishImages(content: string, typing = false): { text: string; images: DishImage[] } {
  const m = content.match(IMAGE_LINE);
  if (!m) return { text: content, images: [] };
  const images = typing ? [] : [...m[0].matchAll(ITEM)].map(([, name, src, caption, page]) => ({ name, src, caption, page }));
  return { text: content.slice(0, m.index), images };
}

export function DishGallery({ images }: { images: DishImage[] }) {
  if (images.length === 0) return null;
  return (
    <div className="mt-2 flex flex-wrap gap-2">
      {images.map((img) => (
        <figure key={img.src} className="w-32">
          <a href={img.page} target="_blank" rel="noopener noreferrer" title={img.caption}>
            {/* eslint-disable-next-line @next/next/no-img-element -- ảnh tĩnh 320×240 webp đã nén sẵn */}
            <img src={img.src} alt={img.name} width={128} height={96} loading="lazy"
                 className="h-24 w-32 rounded-lg object-cover ring-1 ring-hong-phan/50 dark:ring-white/15" />
          </a>
          <figcaption className="mt-0.5 text-[11px] leading-tight font-semibold capitalize">{img.name}</figcaption>
        </figure>
      ))}
    </div>
  );
}
