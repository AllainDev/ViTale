'use client';

import Image from 'next/image';
import { displayVnd, type PriceLocale } from '../../lib/formatVnd';
import { canOptimizeImage } from '../../lib/imageHosts';
import { BrocadeBand, type BrocadePalette } from './BrocadeBand';
import { HeritageStamp } from './HeritageStamp';

/**
 * ProductCard — thẻ sản phẩm (DESIGN-BRIEF mục 5, 6; TASK-R02 bước 4).
 * Ảnh 4:5 bo 4px, con dấu dân tộc góc trên phải (nếu có dữ liệu), tên (font tiêu đề),
 * dòng "Dân tộc · Vùng", giá qua formatVnd, viền 1px vàng đất 30%, không bóng đổ,
 * hover chỉ gạch chân tên. Có `onSelect` ⇒ cả thẻ bấm được (nút phủ toàn thẻ, bàn phím được).
 */
export interface ProductCardProps {
  name: string;
  imageSrc?: string | null;
  imageAlt: string;
  price?: string | number | null;
  locale: PriceLocale;
  /** Nhãn khi không có giá, vd "Ask us" / "Hỏi giá" */
  noPriceLabel: string;
  ethnicity?: string | null;
  region?: string | null;
  /** Tối đa 1 tag, sentence case */
  tag?: string | null;
  brocade?: BrocadePalette;
  onSelect?: () => void;
  priority?: boolean;
  /** sizes cho next/image — mặc định theo lưới 2/3/4 cột */
  sizes?: string;
  className?: string;
  /** data-testid giữ hợp đồng e2e cũ (product-card / product-title / product-price) */
  testIds?: boolean;
}

const FALLBACK_IMAGE = '/placeholder-product.png';

export function ProductCard({
  name,
  imageSrc,
  imageAlt,
  price,
  locale,
  noPriceLabel,
  ethnicity,
  region,
  tag,
  brocade,
  onSelect,
  priority = false,
  sizes = '(min-width: 1024px) 25vw, (min-width: 768px) 33vw, 50vw',
  className = '',
  testIds = false,
}: ProductCardProps) {
  const src = imageSrc || FALLBACK_IMAGE;
  const priceText = displayVnd(price, locale);
  const meta = [ethnicity, region].filter(Boolean).join(' · ');

  return (
    <article
      data-testid={testIds ? 'product-card' : undefined}
      className={`group relative flex flex-col overflow-hidden rounded-[6px] border border-vang-dat/30 bg-giay-do ${
        ethnicity ? 'stamp-press-hover' : ''
      } ${className}`}
    >
      <div className="relative aspect-[4/5] w-full overflow-hidden rounded-[4px] bg-giay-do-dam">
        <Image
          src={src}
          alt={imageAlt}
          fill
          sizes={sizes}
          priority={priority}
          unoptimized={!canOptimizeImage(src)}
          className="object-cover"
        />
        {brocade && (
          <div className="absolute inset-x-0 bottom-0">
            <BrocadeBand palette={brocade} cell={1.6} />
          </div>
        )}
        {ethnicity && (
          <div className="absolute right-2 top-2">
            <HeritageStamp label={ethnicity} size={64} animateOnHover />
          </div>
        )}
      </div>

      <div className="flex flex-1 flex-col gap-1.5 p-4">
        {tag && (
          <span className="self-start rounded-full bg-giay-do-dam px-2.5 py-0.5 text-sm text-nau-canh-gian">{tag}</span>
        )}
        <h3
          data-testid={testIds ? 'product-title' : undefined}
          className="m-0 font-heading text-xl leading-snug text-muc group-hover:underline group-focus-within:underline underline-offset-4"
        >
          {onSelect ? (
            <button
              type="button"
              onClick={onSelect}
              className="text-left after:absolute after:inset-0 after:content-[''] focus-visible:outline-none focus-visible:after:outline focus-visible:after:outline-2 focus-visible:after:outline-offset-2 focus-visible:after:outline-vang-dat-dam focus-visible:after:rounded-[6px]"
            >
              {name}
            </button>
          ) : (
            name
          )}
        </h3>
        {meta && <p className="m-0 text-sm font-bold text-nau-canh-gian">{meta}</p>}
        <p
          data-testid={testIds ? 'product-price' : undefined}
          className="m-0 mt-auto pt-1 text-base font-bold text-nau-canh-gian"
        >
          {priceText ?? noPriceLabel}
        </p>
      </div>
    </article>
  );
}

export default ProductCard;
