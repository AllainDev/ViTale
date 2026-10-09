/**
 * V3-17: dữ liệu có cấu trúc schema.org. Nội dung luôn qua `JSON.stringify` (không nối chuỗi tay);
 * `<` được thoát để chuỗi do admin nhập không đóng được thẻ script.
 */
export function JsonLd({ data }: { data: object | object[] }) {
  const json = JSON.stringify(data).replace(/</g, '\\u003c');
  return <script type="application/ld+json" dangerouslySetInnerHTML={{ __html: json }} />;
}
