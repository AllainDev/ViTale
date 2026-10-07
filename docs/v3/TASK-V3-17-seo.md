# TASK-V3-17 — SEO kỹ thuật

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V3-06, V3-12, V3-15 |
| Effort | M |
| Skill | `nextjs-turbopack`, `frontend-patterns` |

## 1. Mục tiêu (kiểm được)
1. Mỗi URL công khai (`/{lang}/`, `discover`, `dolls`, `passport`, `contact`) có HTML tĩnh với `<title>` ≤ 60 ký tự, `description` ≤ 155, `canonical`, `hreflang` en/vi/x-default, Open Graph + Twitter (ảnh 1200×630).
2. Trang gốc `/{lang}/` (màn 3D) có **chữ thật hiển thị** trong HTML: 1 `h1` + đoạn giới thiệu ViTale/Nàng Tấm + link tới Khám phá/Búp bê (đặt gọn dưới/bên cạnh khung chat — không giấu chữ). Canvas 3D tải sau, LCP là chữ/ảnh poster, không phải WebGL.
3. `sitemap.xml`, `robots.txt` (chặn `/admin`, `/en/account`, `/vi/account`, `/en/login`, `/vi/login`, `/scan`), JSON-LD `Organization` (logo, email, phone, `sameAs` = Facebook/TikTok), `WebSite`, `Product` cho từng búp bê (không có giá thì bỏ `offers`), `TouristAttraction` cho điểm đến công khai.
4. Bản xem trước `*.pages.dev` có `X-Robots-Tag: noindex`.
5. Lighthouse mobile: SEO = 100, Performance ≥ 80 cho `/en/discover` và `/en/dolls`.

## 2. Hiện trạng
- Static export (`output: 'export'`) ⇒ Next đã sinh HTML cho từng `page.tsx` (sau V3-06) — **không cần thêm công cụ prerender**. `metadata` tĩnh ở `app/layout.tsx` + `app/page.tsx`.
- Chưa có `app/sitemap.ts`, `app/robots.ts`. `public/_headers` có sẵn (V31).
- `three`/R3F đã tách ở màn 3D? — kiểm bundle (`next build` in kích thước route).

## 3. Phạm vi file
`app/[lang]/layout.tsx` + các `page.tsx` (`generateMetadata`), TẠO `app/sitemap.ts`, `app/robots.ts` (cần `export const dynamic = 'force-static'`), TẠO `components/seo/JsonLd.tsx`, `components/Canvas.tsx` hoặc component màn 3D (khối chữ giới thiệu), `public/_headers`, TẠO ảnh OG trong `public/og/` (tạo bằng ảnh thật có sẵn, không ảnh AI), `lib/locales/*.ts`.

## 4. Các bước
1. `generateMetadata({ params: { lang } })` cho từng trang, chuỗi lấy từ locales.
2. `sitemap.ts` liệt kê URL × 2 ngôn ngữ với `alternates.languages`; danh sách búp bê + điểm đến lấy từ API lúc build (`NEXT_PUBLIC_API_URL` tuyệt đối khi build) — API không gọi được lúc build ⇒ chỉ trang tĩnh, build vẫn xanh.
3. JSON-LD bằng `<script type="application/ld+json">` (nội dung `JSON.stringify`, không nối chuỗi tay).
4. `_headers`: thêm khối `https://:project.pages.dev/*` ⇒ `X-Robots-Tag: noindex`; asset có hash ⇒ `Cache-Control: public, max-age=31536000, immutable` (nếu Pages chưa tự làm).
5. Ghi hướng dẫn chủ dự án: thêm site vào Google Search Console + Bing Webmaster (xác minh DNS TXT trên Cloudflare), gửi sitemap.

## 5. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `npm run build` rồi `grep -o "<title>[^<]*" out/en/dolls/index.html` | tiêu đề riêng của trang Búp bê |
| `grep -c "hreflang" out/vi/discover/index.html` | ≥ 3 |
| `test -e out/sitemap.xml && test -e out/robots.txt` | có |
| Rich Results Test (thủ công, sau deploy) | không lỗi |

## 6. Commit
`feat(seo): V3-17 metadata từng trang, hreflang, sitemap, robots, JSON-LD`
