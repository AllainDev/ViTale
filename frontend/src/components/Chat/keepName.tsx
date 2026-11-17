import { Children, type ReactNode } from 'react';

// Google Dịch của trình duyệt (dịch trang tiếng Anh sang Việt) biến "Nàng Tấm" thành "Khúc Tấm" / "Hoàn Tấm"
// ⇒ bọc tên riêng bằng translate="no" để giữ nguyên.
const NAME = /((?:Nàng )?Tấm)/;

export function keepName(node: ReactNode): ReactNode {
  return Children.map(node, (c) =>
    typeof c === 'string'
      ? c.split(NAME).map((part, i) => (i % 2 ? <span key={i} translate="no">{part}</span> : part))
      : c,
  );
}
