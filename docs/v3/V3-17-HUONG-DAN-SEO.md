# V3-17 — Việc chủ dự án làm sau khi deploy (SEO)

Agent không có quyền vào Google / Bing / Cloudflare ⇒ các bước dưới đây chủ dự án tự bấm. Mất khoảng 15 phút.

## 1. Kiểm nhanh sau deploy
- Mở `https://vitale.com.vn/robots.txt` và `https://vitale.com.vn/sitemap.xml` ⇒ phải hiện nội dung (không 404).
- Mở `https://<tên-project>.pages.dev/en` ⇒ DevTools › Network › tài liệu đầu tiên ⇒ header `X-Robots-Tag: noindex`. Domain chính `vitale.com.vn` **không** được có header này.
- Dán `https://vitale.com.vn/en/dolls` vào <https://search.google.com/test/rich-results> ⇒ thấy `Organization`, `WebSite`, `Product` (Product chỉ có khi lúc build gọi được API `https://…` — build trên máy dev không có).
- Dán `https://vitale.com.vn/en` vào <https://www.opengraph.xyz> ⇒ ảnh chia sẻ là ảnh nền sen + Nàng Tấm + logo.

## 2. Google Search Console
1. <https://search.google.com/search-console> › Thêm tài sản › **Miền** (Domain) › nhập `vitale.com.vn`.
2. Google đưa một bản ghi TXT `google-site-verification=…`.
3. Cloudflare › `vitale.com.vn` › DNS › Add record › Type `TXT`, Name `@`, Content = chuỗi Google đưa › Save.
4. Quay lại Search Console bấm **Xác minh** (DNS có thể mất vài phút).
5. Menu **Sơ đồ trang web** › nhập `sitemap.xml` › Gửi.

## 3. Bing Webmaster Tools
1. <https://www.bing.com/webmasters> › đăng nhập › **Import từ Google Search Console** (nhanh nhất), hoặc thêm site thủ công rồi xác minh bằng TXT trên Cloudflare như trên.
2. Sitemaps › gửi `https://vitale.com.vn/sitemap.xml`.

## 4. Lighthouse (sau deploy)
Chrome › mở `https://vitale.com.vn/en/discover` và `/en/dolls` › DevTools › Lighthouse › Mobile › chọn SEO + Performance › Analyze. Mục tiêu: SEO = 100, Performance ≥ 80. Gửi ảnh kết quả cho agent ở V3-23 nếu thấp hơn.
