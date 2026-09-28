# ViTale — Thiết kế lại trang Búp bê (Dolls) · bộ prompt D10

Thư mục này là kế hoạch + prompt để AI coding agent (Claude Code CLI + MiniMax-M3) thiết kế lại
màn hình **Búp bê** (`?screen=collections`) thành **trang giới thiệu sản phẩm**: danh sách búp bê
và **trang chi tiết từng búp bê** (`?screen=collections&doll=<slug>`).

> Không có giỏ hàng. Trang búp bê CHỈ giới thiệu sản phẩm. Muốn mua → nút dẫn sang **Liên hệ**
> (form tự chọn loại "Hỏi về sản phẩm" và điền sẵn tên búp bê).

## Đọc theo thứ tự
1. `../DESIGN-BRIEF.md` — hệ màu, font, con dấu, thổ cẩm, chuyển động (nguồn sự thật chung).
2. `DOLLS-BRIEF.md` — thiết kế riêng của trang Búp bê: bố cục, nội dung, dữ liệu, ảnh.
3. `TASK-Pxx-*.md` — CHỈ làm đúng task được giao.

## Prompt khởi động (dán vào Claude Code mỗi lần làm 1 task)

```
Bạn là kỹ sư full-stack cẩn thận đang làm trên repo ViTale (Next.js 16 + .NET 10).
1. Đọc AGENTS.md, docs/redesign/DESIGN-BRIEF.md, docs/redesign/dolls/DOLLS-BRIEF.md.
2. Đọc docs/redesign/dolls/TASK-PXX-....md (task tôi chỉ định) và CHỈ làm đúng task đó.
   Chỉ sửa các file được liệt kê trong mục "File được sửa". Thấy lỗi khác → ghi vào
   docs/redesign/dolls/FINDINGS.md, KHÔNG tự sửa.
3. Đọc file thật trước khi sửa. Nếu code thật khác mô tả trong task → DỪNG, hỏi tôi.
4. Mọi chỗ ghi [CẦN XÁC NHẬN] là dữ liệu chủ dự án chưa chốt: dùng đúng giá trị tạm ghi trong
   DOLLS-BRIEF mục 8, KHÔNG tự bịa thông tin văn hoá, giá, kích thước.
5. Làm xong: chạy đủ mục "Kiểm chứng" của task. Sửa hết lỗi do mình gây ra.
6. Commit 1 lần trên main, author "AllainDev <blablovcl@gmail.com>", message đúng mục "Commit".
   KHÔNG push.
7. Báo cáo: file đã sửa, vì sao, kết quả kiểm chứng, còn gì chưa làm. Rồi DỪNG chờ tôi xác nhận.
Task hôm nay: TASK-P00
```

## Thứ tự & mức độ

| Task | Nội dung | Phụ thuộc | Độ khó / effort gợi ý |
|---|---|---|---|
| P00 | Khảo sát, không sửa code — xác minh các giả định của kế hoạch | — | Dễ · low |
| P01 | Backend: mở rộng `Product` + bảng `product_images` + migration | P00 | Khó · high |
| P02 | Backend: seed "Nàng Tấm" (giữ đúng id cũ) + API danh sách/chi tiết | P01 | Trung bình · medium |
| P03 | Admin: form sản phẩm có các trường mới + quản lý bộ ảnh | P02 | Trung bình · medium |
| P04 | Frontend: tách màn hình Búp bê ra `components/dolls/`, lớp dữ liệu, i18n | P02 | Trung bình · medium |
| P05 | Frontend: trang danh sách búp bê | P04 | Trung bình · medium |
| P06 | Frontend: trang chi tiết búp bê (gallery, câu chuyện, trang phục, trong hộp…) | P05 | Khó · high |
| P07 | Nút "Hỏi về búp bê này" → Liên hệ điền sẵn | P06 | Dễ · low |
| P08 | Kiểm tra tổng: song ngữ, a11y, mobile, e2e, hiệu năng ảnh | P07 | Trung bình · medium |
| P09 | Song ngữ rõ ràng, thiệp câu chuyện, QR trong hộp, sửa URL API (đã làm — xem P09-REPORT) | P08 | — |
| P10 | Hộ chiếu AI song ngữ: tên điểm check-in, chương truyện, voucher | P09 | Khó · high |

## Tài sản đã có sẵn trong repo
`frontend/public/images/dolls/nang-tam/` (đã chép từ ảnh chủ dự án + Google Drive bao bì):

| File | Nội dung | Dùng ở |
|---|---|---|
| `nang-tam-trong-hop.webp` | **Sản phẩm hoàn chỉnh**: búp bê đội nón quai thao, cầm sen, đứng trong hộp quà Nàng Tấm có cửa sổ (1024×1024) | **Ảnh chính (cover)**, mục "Trong hộp" |
| `nang-tam-non-quai-thao.webp` | Búp bê đội nón quai thao, cầm sen, nền trắng sáng | Gallery, ảnh hover trên thẻ |
| `nang-tam-non-quai-thao-hoa-tiet.webp` | Nón quai thao viền chỉ đỏ zigzag, hoa sen nở | Gallery |
| `nang-tam-non-la.webp` | Đội nón lá, cầm sen | Gallery |
| `nang-tam-khong-non.webp` | Không đội nón, thấy rõ tóc tết + áo | Gallery, mục "Trang phục" |
| `nang-tam-character-sheet.webp` | Tranh nhân vật 3 góc (trước/nghiêng/sau), nền trắng | Mục "Trang phục" |
| `nang-tam-box-front.webp` | Mặt trước hộp dạng trải phẳng (file in) — ô cửa sổ trong suốt | Dự phòng, không dùng mặc định |
| `nang-tam-box-side.webp` | Mặt bên hộp: "Nàng Tấm Story" + tranh nhân vật nháy mắt | Mục "Câu chuyện" |

File thiết kế gốc (PSD/AI/PDF bao bì, FBX mascot) nằm trên Google Drive của chủ dự án — agent KHÔNG cần tải.
