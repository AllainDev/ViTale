# TASK-R03 — Trang chủ

## Đọc trước
Toàn bộ `DESIGN-BRIEF.md`. Dùng component từ R02.

## Xoá khỏi trang chủ
- Khối lặp "Artisan Archives / Timeless Craft, Modern Discovery" (trùng với "Tác phẩm thủ công").
- Câu về "Michelin recommendations" và các câu sáo rỗng ("Awakened by algorithms", "Seamlessly...").
- Nhãn "Zero-Waste Packaging" trôi nổi trên ảnh hero.

## Cấu trúc mới (theo thứ tự)

```
[Header]
┌ HERO ───────────────────────────────────────────┐
│ Trái (desktop) / trên (mobile):                  │
│  h1: Every doll wears a story.                   │
│  script VI: Mỗi búp bê, một câu chuyện.          │
│  p : Handmade wool dolls dressed in the          │
│      traditional clothes of Vietnam's peoples.   │
│      Scan the tag and the doll tells you         │
│      where she comes from.                       │
│  [Meet the dolls]  [Visit us in Hanoi]           │
│ Phải: ảnh búp bê lớn, mép giấy xé, trống đồng mờ │
│       phía sau, dải thổ cẩm H'Mông dưới ảnh,     │
│       con dấu dân tộc "đóng" xuống góc ảnh       │
└──────────────────────────────────────────────────┘
─ BrocadeBand (brand) ─
┌ THE PEOPLES BEHIND THE DOLLS ────────────────────┐
│ h2 + 1 câu giới thiệu                             │
│ Hàng thẻ cuộn ngang (mobile) / lưới (desktop):   │
│ mỗi thẻ = ảnh búp bê + con dấu + tên dân tộc +   │
│ vùng + 1 câu về trang phục                       │
│ Dữ liệu: CHỈ những dân tộc đang có búp bê        │
│ [CẦN XÁC NHẬN danh sách]                          │
└──────────────────────────────────────────────────┘
┌ HOW IT WORKS (quy trình thật → được đánh số) ────┐
│ 1 Choose your doll                               │
│ 2 Scan the tag on her dress                      │
│ 3 Open your AI Passport and collect the stamp    │
│ Minh hoạ: 3 con dấu, dấu thứ 3 dạng chưa sưu tầm  │
└──────────────────────────────────────────────────┘
┌ MADE BY HAND (nền giay-do-dam) ──────────────────┐
│ Ảnh tay đang móc len + đoạn văn ngắn về chất     │
│ liệu, người làm, bao bì không rác thải           │
│ (giữ đúng các khẳng định hiện có; chi tiết       │
│ nghệ nhân [CẦN XÁC NHẬN])                         │
└──────────────────────────────────────────────────┘
┌ FOR TRAVELLERS ──────────────────────────────────┐
│ 3 ý thực tế, dạng danh sách có icon nét mảnh:    │
│ - Kích thước/cân nặng, vừa hành lý [CẦN XÁC NHẬN] │
│ - Nhận tại cửa hàng / giao tới khách sạn          │
│   [CẦN XÁC NHẬN]                                  │
│ - Thanh toán: thẻ / tiền mặt [CẦN XÁC NHẬN]       │
└──────────────────────────────────────────────────┘
┌ FROM THE COLLECTION ─────────────────────────────┐
│ 3–4 ProductCard + link "See all dolls"           │
└──────────────────────────────────────────────────┘
[Footer]
```

## Ghi chú kỹ thuật
- Hero: một chuyển động duy nhất khi tải trang (ảnh hiện + dấu đóng), tổng ≤ 800ms, tắt khi reduced-motion.
- Ảnh hero dùng `next/image` với `priority`. Giữ ảnh hiện có làm tạm, alt mô tả thật.
- Toàn bộ chữ đưa vào file dịch (EN là chính, VI có bản tương ứng — viết bản VI tự nhiên, không dịch máy từng chữ).
- Nếu dữ liệu sản phẩm chưa có trường dân tộc/vùng: tạo mảng dữ liệu tĩnh tạm trong `lib/`, đánh dấu TODO, KHÔNG sửa DB/API.

## Tiêu chí hoàn thành
- Ở 375px: hero thấy được tiêu đề + nút chính mà không cần cuộn; không cuộn ngang.
- Không còn section trùng lặp. Build + lint sạch.

## Dừng lại
Báo cáo kèm danh sách mọi `[CẦN XÁC NHẬN]` đã chèn. Chờ xác nhận.
