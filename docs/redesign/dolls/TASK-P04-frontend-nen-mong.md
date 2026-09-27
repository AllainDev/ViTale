# TASK-P04 — Frontend: tách màn hình Búp bê, lớp dữ liệu, i18n, điều hướng

## Mục tiêu
Chuẩn bị nền móng; giao diện sau task này GIỐNG gần như cũ (chỉ đổi nguồn dữ liệu + cấu trúc file).

## File được sửa / tạo
- Mới: `frontend/src/components/dolls/{types.ts, dollsApi.ts, dollsFallback.ts, useDollRoute.ts, DollsScreen.tsx}`
- Sửa: `frontend/src/components/Canvas.tsx` (CHỈ khối màn hình collections — số dòng theo P00 mục 1)
- Sửa: `frontend/src/components/CanvasWrapper.tsx` (xoá `doll` khỏi URL khi rời collections)
- Sửa: `frontend/src/lib/locales/en.ts`, `frontend/src/lib/locales/vi.ts` (thêm khoá `dolls` — DOLLS-BRIEF mục 7)
- Mới: `frontend/src/components/dolls/__tests__/{dollsApi.test.ts, useDollRoute.test.ts}`

## Các bước
1. `types.ts`: `DollSummary` (khớp CollectionItemDto mới, camelCase), `DollDetail` (khớp ProductDetailDto), `DollImage`,
   `OutfitItem`, `LocalizedText`. Helper `pickLang(en, vi, lang)` trả bản theo ngôn ngữ, thiếu thì lấy bản còn lại.
2. `dollsApi.ts`: base URL giống code cũ trong Canvas (`NEXT_PUBLIC_API_URL`, tự thêm `/api/v1`).
   `fetchDolls(signal)` → `DollSummary[]`; `fetchDoll(slug, signal)` → `DollDetail | null` (404 → null).
   Lỗi mạng / 5xx → dùng `dollsFallback` (KHÔNG nuốt lỗi 404 thành fallback). Hỗ trợ AbortController.
3. `dollsFallback.ts`: dữ liệu Nàng Tấm giống hệt seed P02 (ảnh trong `/images/dolls/nang-tam/`). Dữ liệu này thay cho
   `ALL_PRODUCTS` trên màn hình Búp bê. KHÔNG xoá `ALL_PRODUCTS` khỏi `data.ts` (nơi khác có thể dùng) — ghi FINDINGS nếu thấy thừa.
4. `useDollRoute.ts`: hook trả `{ slug, openDoll(slug), closeDoll() }` theo DOLLS-BRIEF mục 3
   (`pushState`, `popstate`, cuộn lên đầu, trả focus). SSR-safe (chỉ đọc `window` trong effect).
5. `DollsScreen.tsx`: nhận `{ t, language, onNavigate }`. Tạm thời: nếu `slug` rỗng → render lưới thẻ NHƯ CŨ
   (chép JSX cũ từ Canvas, giữ `data-testid`); nếu có slug → `<p>` "Detail coming in P06" + nút back. Tiêu đề h1 đổi thành
   `t.dolls.title` ("Meet the dolls"). Lọc chỉ `productType === 'Doll'` (DOLLS-BRIEF mục 8 #9).
6. `Canvas.tsx`: thay toàn bộ khối collections bằng
   `<div style={{ display: activeScreen === 'collections' ? 'block' : 'none' }}><DollsScreen .../></div>`
   (giữ cách ẩn/hiện bằng display như cũ). Xoá state/fetch `apiProducts` chỉ khi không còn chỗ nào khác dùng — dùng grep kiểm tra.
7. `CanvasWrapper.tsx`: trong effect đồng bộ URL, nếu `activeScreen !== 'collections'` thì `next.delete('doll')`.
8. i18n: thêm đủ khoá mục 7 cho cả EN và VI; kiểu dữ liệu 2 file phải khớp (build lỗi nếu thiếu khoá).
9. Test Jest: fallback khi fetch ném lỗi; 404 → null; `useDollRoute` open → URL có `doll=nang-tam`, popstate → slug rỗng.
10. Cập nhật `frontend/e2e/showcase.spec.ts`: regex tiêu đề thành `/Meet the dolls|Gặp gỡ các nàng búp bê/i`
    (file này được phép sửa trong task này).

## Kiểm chứng
`npm run lint`, `npm run build`, `npx jest` PASS. Mở `/?screen=collections` thấy thẻ Nàng Tấm; `/?screen=collections&doll=nang-tam`
thấy placeholder; Back quay lại danh sách; bấm menu "Contact" → URL không còn `doll`.

## Commit
`refactor(dolls): P04 tách màn hình Búp bê và thêm lớp dữ liệu/điều hướng`

## Dừng lại
Báo cáo, chờ xác nhận.
