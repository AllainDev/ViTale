import type { ReactNode } from 'react';

/**
 * SectionTitle — tiêu đề + một dòng viết tay (Dancing Script) bên dưới.
 * D10-P09: dòng viết tay dùng CÙNG ngôn ngữ đang chọn (không trộn Anh/Việt ngoài trang chủ),
 * nên không gắn lang riêng — kế thừa <html lang>.
 */
export interface SectionTitleProps {
  title: ReactNode;
  /** Dòng viết tay (Dancing Script), cùng ngôn ngữ với tiêu đề. */
  script?: string;
  description?: ReactNode;
  onDark?: boolean;
  align?: 'left' | 'center';
  id?: string;
  as?: 'h1' | 'h2';
  className?: string;
}

export function SectionTitle({
  title,
  script,
  description,
  onDark = false,
  align = 'left',
  id,
  as: Heading = 'h2',
  className = '',
}: SectionTitleProps) {
  return (
    <div className={`flex flex-col gap-2.5 ${align === 'center' ? 'items-center text-center' : ''} ${className}`}>
      <Heading id={id} className={`m-0 ${onDark ? 'text-giay-do' : 'text-hong-sen'}`}>
        {title}
      </Heading>
      {script && (
        <p className={`script-vi m-0 ${onDark ? 'text-vang-non' : ''}`}>
          {script}
        </p>
      )}
      {description && (
        <p className={`prose-line m-0 ${onDark ? 'text-giay-do' : 'text-muc'}`}>{description}</p>
      )}
    </div>
  );
}

export default SectionTitle;
