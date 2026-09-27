import type { ReactNode } from 'react';

/**
 * SectionTitle — h2 tiếng Anh + một dòng tiếng Việt viết tay (Dancing Script) bên dưới
 * (DESIGN-BRIEF mục 4, 6). Dòng tiếng Việt luôn có lang="vi".
 */
export interface SectionTitleProps {
  title: ReactNode;
  /** Dòng tiếng Việt viết tay. Bỏ trống khi đang ở chế độ VI và title đã là tiếng Việt. */
  scriptVi?: string;
  description?: ReactNode;
  onDark?: boolean;
  align?: 'left' | 'center';
  id?: string;
  as?: 'h1' | 'h2';
  className?: string;
}

export function SectionTitle({
  title,
  scriptVi,
  description,
  onDark = false,
  align = 'left',
  id,
  as: Heading = 'h2',
  className = '',
}: SectionTitleProps) {
  return (
    <div className={`flex flex-col gap-2.5 ${align === 'center' ? 'items-center text-center' : ''} ${className}`}>
      <Heading id={id} className={`m-0 ${onDark ? 'text-giay-do' : 'text-vang-dat-dam'}`}>
        {title}
      </Heading>
      {scriptVi && (
        <p lang="vi" className={`script-vi m-0 ${onDark ? 'text-vang-dat' : ''}`}>
          {scriptVi}
        </p>
      )}
      {description && (
        <p className={`prose-line m-0 ${onDark ? 'text-giay-do' : 'text-muc'}`}>{description}</p>
      )}
    </div>
  );
}

export default SectionTitle;
