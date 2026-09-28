# DOLLS-BRIEF — Trang Búp bê (nguồn sự thật cho bộ task P00–P08)

Kế thừa toàn bộ `../DESIGN-BRIEF.md` (màu `hong-sen`/`vang-non`/`giay-do`…, font Fraunces SOFT + Nunito
+ Dancing Script, con dấu hộ chiếu, BrocadeBand, DongSonDrum, animation `--ease-out-soft`, `data-reveal`).
File này chỉ ghi phần RIÊNG của trang Búp bê. Mâu thuẫn → file này thắng cho trang Búp bê.

---

## 1. Mục tiêu

Khách du lịch nước ngoài đang ở Việt Nam, lướt điện thoại, vào trang Búp bê phải trong ~5 giây hiểu:
1. Đây là **búp bê móc len thủ công**, mỗi nàng mang **một nét văn hoá Việt** (Nàng Tấm = cô gái Quan họ, áo tứ thân, nón quai thao, cầm hoa sen).
2. Búp bê **biết kể chuyện**: quét thẻ → Hộ chiếu AI → trò chuyện với Nàng Tấm 3D.
3. Là **món quà đẹp, gọn, có hộp quà riêng**, mang về nước được.
4. Muốn mua → **bấm "Ask about this doll"** → sang Liên hệ, form đã điền sẵn.

Chỉ số thành công: tỉ lệ bấm "Ask about this doll" / lượt xem trang chi tiết.

**Không làm:** giỏ hàng, thanh toán, chọn biến thể, đánh giá sao, bộ đếm "còn X sản phẩm", đếm ngược,
review giả, huy hiệu "Best seller" tự bịa.

## 2. Nhân vật chính hiện tại: Nàng Tấm

Dữ liệu lấy từ bao bì thật (Google Drive) và ảnh chủ dự án:

- Tên: **Nàng Tấm**. Tên sản phẩm trên hộp: *"Nàng Tấm – AI Travel Companion"*.
- Trang phục: áo tứ thân hồng cánh sen, yếm đỏ gạch, áo lót vàng, thắt lưng xanh ngọc + cam, váy đen,
  guốc/dép quai đen, tóc tết dài, cầm hoa sen hồng. Nón: quai thao (có quai lụa đỏ mận) HOẶC nón lá.
- Chất liệu (hộp ghi): *Organic yarn*. Xuất xứ: *Made in Vietnam*.
- Câu chuyện (dịch/viết lại ngắn từ mặt hộp "Nàng Tấm Story" — giữ ý, không thêm sự kiện):
  - EN: "Born from a fairy tale every Vietnamese child grows up with, Nàng Tấm returns in a new form — modern,
    graceful and full of spirit. She wears the áo tứ thân and carries a lotus. Scan her tag and she becomes your
    travel companion: stories of history, places worth the detour, and the food of the S-shaped land."
  - VI: "Bước ra từ câu chuyện cổ tích tuổi thơ của mọi người Việt, Nàng Tấm trở lại trong dáng vẻ mới — hiện đại,
    duyên dáng và đầy sức sống. Nàng mặc áo tứ thân, tay cầm hoa sen. Quét thẻ trên váy, nàng thành người bạn đồng hành:
    kể chuyện lịch sử, gợi ý nơi đáng ghé và những món ngon khắp dải đất hình chữ S."
- **Ảnh sản phẩm hoàn chỉnh** (`nang-tam-trong-hop.webp`): búp bê đội nón quai thao (quai lụa đỏ mận), cầm hoa sen móc len,
  đứng trong hộp quà xanh ngọc nhạt có cửa sổ; hộp in logo VITALE, chữ "Nàng Tấm" nhũ vàng, Tháp Rùa, hoa sen, đàn nguyệt, sóng nước.
  Đây là ẢNH BÌA của sản phẩm (thẻ, khối nổi bật, ảnh đầu gallery) — cho khách thấy ngay "món quà có hộp đẹp".
- **Phụ kiện: một sản phẩm, KHÔNG có lựa chọn biến thể.** Các ảnh khác nhau (nón quai thao / nón lá / không nón)
  chỉ là **ảnh trong gallery** và mục "Trong hộp". Không làm nút chọn kiểu, không đổi giá theo ảnh.

## 2b. Mã QR — CẬP NHẬT D10-P09
Mã QR mở Hộ chiếu AI nằm trên **tấm thiệp câu chuyện trong hộp quà** (không may trên váy), chỉ có khi mua búp bê.
Ảnh thiệp trên web (`nang-tam-card-en.webp` / `-vi.webp`, nguồn `card-src/`) chỉ để TRANG TRÍ: ô QR là biểu tượng, không quét được.
Bước "How she talks": 1) Mở hộp quà, tìm tấm thiệp · 2) Quét mã QR trên thiệp · 3) Mở Hộ chiếu AI, trò chuyện 3D.

## 3. Kiến trúc thông tin & URL

Giữ mô hình 1 trang, đổi màn hình bằng `?screen=` (để phần 3D không tải lại):

| URL | Hiển thị |
|---|---|
| `/?screen=collections` | Danh sách búp bê |
| `/?screen=collections&doll=nang-tam` | Chi tiết búp bê có `slug = nang-tam` |
| `/?screen=contact&topic=product&doll=nang-tam` | Liên hệ, form chọn sẵn "About a doll", điền sẵn lời nhắn |

Quy tắc:
- Giữ nguyên khoá màn hình `collections` (e2e và SiteHeader đang dùng). Nhãn menu vẫn "Dolls / Búp bê".
- Mở chi tiết = `history.pushState` thêm `doll=<slug>` (nút Back của trình duyệt quay lại danh sách).
  Đóng chi tiết = `history.back()` nếu trang trước là danh sách, ngược lại `replaceState` xoá `doll`.
- Lắng nghe `popstate` để đồng bộ state với URL.
- Khi `activeScreen` khác `collections` → xoá tham số `doll` khỏi URL (sửa trong `CanvasWrapper.tsx`).
- Slug không tồn tại → khung "We couldn't find this doll" + nút "See all dolls". Không crash.
- Mở chi tiết → cuộn lên đầu (tôn trọng reduced-motion), đặt focus vào `h1` của trang chi tiết.
- `document.title`: danh sách "Dolls — ViTale"; chi tiết "Nàng Tấm — ViTale" (đặt phía client).

## 4. Trang DANH SÁCH (`?screen=collections`)

```
[SiteHeader trắng, gọn — giữ nguyên]
┌ INTRO (căn trái, container 1200) ─────────────────────────────┐
│ h1 (Fraunces): Meet the dolls                                 │
│ script (Dancing Script, chu-phu): Gặp gỡ các nàng búp bê       │
│ p (max 60ch): Each ViTale doll is crocheted by hand in        │
│   Vietnam and dressed in a piece of Vietnamese culture.       │
│   Scan her tag, and she tells you her story.                  │
│ [chip lọc vùng — CHỈ hiện khi có ≥2 vùng có búp bê]            │
└───────────────────────────────────────────────────────────────┘
┌ FEATURED DOLL (sản phẩm Doll có isHighlight, hoặc Doll đầu) ──┐
│ desktop: ảnh 7/12 trái | thông tin 5/12 phải                  │
│ mobile : ảnh trên, thông tin dưới                            │
│ Ảnh: cover 4:5, mép giấy xé (clip-path), DongSonDrum mờ phía │
│   sau (opacity .08), BrocadeBand 'kinh' dưới đáy ảnh,         │
│   HeritageStamp góc trên-phải ảnh ("đóng" khi hiện ra)        │
│ Thông tin: stamp nhỏ + tên (h2) + dòng script VI +            │
│   subtitle (AI travel companion · Hand-crocheted) +           │
│   2 câu hook + giá (hoặc "Price on request") +                │
│   [Meet Nàng Tấm] (primary → chi tiết)                         │
│   [Ask about her] (outline → Liên hệ điền sẵn)                 │
└───────────────────────────────────────────────────────────────┘
─ BrocadeBand brand ─
┌ GRID "All dolls" — CHỈ render khi có ≥2 búp bê ───────────────┐
│ 1 cột <640px · 2 cột ≥640 · 3 cột ≥1024, gap 24/32px          │
│ DollCard (mục 6)                                              │
└───────────────────────────────────────────────────────────────┘
┌ "More dolls are on the way" — khi chỉ có 1 búp bê ────────────┐
│ 1 dòng + 2–3 con dấu mờ dạng "chưa sưu tầm" (không ghi tên dân │
│ tộc cụ thể nếu chưa xác nhận) [CẦN XÁC NHẬN có hiện hay không] │
└───────────────────────────────────────────────────────────────┘
┌ HOW SHE TALKS (quy trình thật → được đánh số) ────────────────┐
│ 1 Find the tag sewn on her dress                             │
│ 2 Scan it with your phone camera                             │
│ 3 Open your AI Passport and chat with her in 3D              │
│ link nhỏ: "See your AI Passport" (→ ?screen=passport)         │
└───────────────────────────────────────────────────────────────┘
┌ GIFT BAND (nền hong-nhat) ────────────────────────────────────┐
│ h3: Buying a gift in Vietnam?                                 │
│ p : Tell us which doll you'd like and where you're staying.   │
│     We'll reply with price and how to get her to you.         │
│ [Contact us] (primary → ?screen=contact&topic=product)        │
└───────────────────────────────────────────────────────────────┘
[SiteFooter — giữ nguyên]
```

Sản phẩm không phải búp bê (ProductType ≠ Doll, vd vỏ hộ chiếu): KHÔNG hiện trên trang này ở bản D10
[CẦN XÁC NHẬN — xem mục 8]. Chỉ lọc ở frontend, API vẫn trả đủ.

## 5. Trang CHI TIẾT (`?screen=collections&doll=<slug>`)

```
← All dolls   (link quay lại, trên cùng, căn trái)
┌───────────────────────────────┬──────────────────────────────┐
│ GALLERY (desktop 7/12, sticky │ INFO (5/12)                  │
│  top 88px)                    │ HeritageStamp 72px "QUAN HỌ" │
│ ảnh chính 4:5, bo 4px         │ h1: Nàng Tấm                 │
│ chú thích ảnh nhỏ bên dưới    │ script: Cô gái Quan họ        │
│  ("With her quai thao hat")   │ subtitle chu-phu:            │
│ thumbnails hàng ngang 64px     │  AI travel companion ·       │
│ (mobile: vuốt ngang, chấm      │  Hand-crocheted in Vietnam   │
│  trang, không thumbnails)      │ Giá / "Price on request"     │
│ bấm ảnh → Lightbox toàn màn    │ hook 2–3 câu                 │
│                               │ [Ask about this doll] primary │
│                               │ [How she talks ↓] ghost       │
│                               │ Trust row 4 icon nét mảnh:   │
│                               │  Handmade · Organic yarn ·   │
│                               │  Gift box included ·         │
│                               │  Made in Vietnam             │
└───────────────────────────────┴──────────────────────────────┘
─ BrocadeBand 'kinh' ─
┌ HER STORY — h2 "Her story" / script "Chuyện của nàng" ────────┐
│ Trái: đoạn câu chuyện (mục 2), max 60ch                      │
│ Phải: ảnh nang-tam-box-side.webp (mặt hộp) nghiêng -2°        │
└───────────────────────────────────────────────────────────────┘
┌ WHAT SHE WEARS — "What she wears" / "Trang phục của nàng" ────┐
│ Ảnh character-sheet (3 góc) + danh sách chú giải đánh dấu     │
│ bằng chấm màu (không đánh số vì không phải quy trình):        │
│  ● Nón quai thao — [mô tả ngắn, CẦN XÁC NHẬN nội dung]         │
│  ● Áo tứ thân · ● Yếm · ● Thắt lưng lụa · ● Hoa sen            │
│ Mỗi mục: tên tiếng Việt có dấu (in đậm) + 1 câu EN giải thích │
└───────────────────────────────────────────────────────────────┘
┌ IN THE BOX — "In the box" / "Trong hộp có gì" ────────────────┐
│ Ảnh nang-tam-trong-hop bên trái (bo 4px, nền giay-do-dam)      │
│ Danh sách phụ kiện (từ dữ liệu `accessories`) dạng checklist   │
│ [CẦN XÁC NHẬN danh sách thật]                                 │
└───────────────────────────────────────────────────────────────┘
┌ DETAILS — bảng <dl> 2 cột (mobile: accordion <details>) ──────┐
│ Material · Height · Weight · Made in · Care                   │
│ Giá trị trống → ẩn dòng đó (không hiện "N/A")                  │
└───────────────────────────────────────────────────────────────┘
┌ HOW SHE TALKS (id="how-she-talks") — 3 bước như trang danh sách │
│ + [Open AI Passport] (→ ?screen=passport)                       │
└───────────────────────────────────────────────────────────────┘
┌ CTA BAND nền hong-nhat: "Would you like to take Nàng Tấm home?"│
│ [Ask about this doll]                                          │
└───────────────────────────────────────────────────────────────┘
┌ MORE DOLLS — chỉ khi có ≥2 búp bê: 3 DollCard khác            │
└───────────────────────────────────────────────────────────────┘
Mobile (<768px): thanh dính đáy màn hình (StickyAskBar), nền trắng
viền trên hong-phan: [tên + giá] … [Ask about this doll]. Hiện khi nút
CTA chính đã cuộn khỏi màn hình (IntersectionObserver); ẩn khi thấy CTA BAND.
Chừa padding-bottom cho footer để không che nội dung.
```

## 6. Thành phần

| Component | Đường dẫn | Ghi chú |
|---|---|---|
| `DollsScreen` | `components/dolls/DollsScreen.tsx` | Đọc `doll` từ URL → render `DollList` hoặc `DollDetail` |
| `DollList` | `components/dolls/DollList.tsx` | Intro, Featured, Grid, HowSheTalks, GiftBand |
| `FeaturedDoll` | `components/dolls/FeaturedDoll.tsx` | |
| `DollCard` | `components/dolls/DollCard.tsx` | Thay khối `<article>` cũ trong Canvas; GIỮ `data-testid="product-card"`, `product-title`, `product-price` |
| `DollDetail` | `components/dolls/DollDetail.tsx` | |
| `DollGallery` | `components/dolls/DollGallery.tsx` | + `Lightbox.tsx` |
| `DollFacts` | `components/dolls/DollFacts.tsx` | `<dl>` / accordion |
| `HowSheTalks` | `components/dolls/HowSheTalks.tsx` | Dùng chung list + detail |
| `StickyAskBar` | `components/dolls/StickyAskBar.tsx` | Chỉ mobile |
| `dollsApi.ts` | `components/dolls/dollsApi.ts` | fetch list/detail + fallback tĩnh |
| `dollsFallback.ts` | `components/dolls/dollsFallback.ts` | Dữ liệu tĩnh Nàng Tấm (khi API lỗi) |
| `types.ts` | `components/dolls/types.ts` | `DollSummary`, `DollDetail`, `DollImage`, `Accessory` |

Tái dùng, KHÔNG viết lại: `ui/HeritageStamp`, `ui/BrocadeBand`, `ui/DongSonDrum`, `ui/Button`, `ui/SectionTitle`,
`site/RevealObserver`, `lib/formatVnd.displayVnd`.

**DollCard:** toàn thẻ là một `<a href="?screen=collections&doll=slug">` (chặn mặc định, gọi `openDoll(slug)`;
Ctrl/Cmd+click vẫn mở tab mới). Ảnh 4:5, ảnh thứ 2 (`secondaryImage`) crossfade khi hover (chỉ `@media (hover:hover)`),
HeritageStamp 48px góc trên-phải, BrocadeBand 'kinh' cao 10px dưới ảnh. Dưới: tên (Fraunces 22px), subtitle 1 dòng,
giá hoặc "Price on request". Viền 1px `hong-phan`, bo 6px, không bóng xám; `card-lift` khi hover.

**DollGallery:** ảnh chính `<img>` có `width/height` (chống nhảy layout), `loading="eager"` + `fetchpriority="high"` cho ảnh đầu,
còn lại `lazy`. Thumbnails là `<button aria-label="Show image 2 of 4: With her conical hat">`, `aria-current` cho ảnh đang chọn.
Phím ←/→ đổi ảnh khi gallery có focus. Mobile: `scroll-snap-type: x mandatory`, chấm chỉ vị trí.
Crossfade 400ms `--ease-out-soft`. Lightbox: `<dialog>` gốc, Esc đóng, bẫy focus, trả focus về ảnh đã bấm, nền tối 85%.

## 7. Nội dung giao diện (song ngữ — thêm vào `lib/locales/en.ts` & `vi.ts` dưới khoá `dolls`)

| Khoá | EN | VI |
|---|---|---|
| title | Meet the dolls | Gặp gỡ các nàng búp bê |
| scriptLine | Gặp gỡ các nàng búp bê | Meet the dolls |
| intro | Each ViTale doll is crocheted by hand in Vietnam and dressed in a piece of Vietnamese culture. Scan her tag, and she tells you her story. | Mỗi búp bê ViTale được móc tay tại Việt Nam, khoác trên mình một nét văn hoá Việt. Quét thẻ, nàng sẽ kể bạn nghe câu chuyện của mình. |
| filterAll | All | Tất cả |
| meetHer | Meet {name} | Gặp {name} |
| askAboutHer | Ask about her | Hỏi về nàng |
| askAboutDoll | Ask about this doll | Hỏi về búp bê này |
| priceOnRequest | Price on request | Liên hệ để biết giá |
| backToAll | All dolls | Tất cả búp bê |
| herStory | Her story | Chuyện của nàng |
| whatSheWears | What she wears | Trang phục của nàng |
| inTheBox | In the box | Trong hộp có gì |
| details | Details | Thông tin |
| material / height / weight / madeIn / care | Material / Height / Weight / Made in / Care | Chất liệu / Chiều cao / Cân nặng / Nơi làm / Bảo quản |
| howSheTalks | How she talks | Nàng trò chuyện thế nào |
| step1/2/3 | Find the tag sewn on her dress · Scan it with your phone camera · Open your AI Passport and chat with her in 3D | Tìm thẻ may trên váy nàng · Quét bằng camera điện thoại · Mở Hộ chiếu AI và trò chuyện với nàng 3D |
| openPassport | Open AI Passport | Mở Hộ chiếu AI |
| giftTitle | Buying a gift in Vietnam? | Mua quà ở Việt Nam? |
| giftBody | Tell us which doll you'd like and where you're staying. We'll reply with the price and how to get her to you. | Cho chúng tôi biết bạn thích búp bê nào và đang ở đâu. Chúng tôi sẽ báo giá và cách gửi nàng tới bạn. |
| takeHome | Would you like to take {name} home? | Bạn muốn đưa {name} về nhà? |
| trust | Handmade · Organic yarn · Gift box included · Made in Vietnam | Làm thủ công · Len hữu cơ · Kèm hộp quà · Sản xuất tại Việt Nam |
| moreComing | More dolls are on the way. | Các nàng búp bê khác đang trên đường tới. |
| notFound | We couldn't find this doll. | Không tìm thấy búp bê này. |
| imageOf | Image {n} of {total} | Ảnh {n}/{total} |
| askMessage | Hi ViTale, I'd like to ask about {name}. | Chào ViTale, mình muốn hỏi về {name}. |

**CẬP NHẬT D10-P09:** ngoài trang chủ, KHÔNG trộn Anh/Việt. Dòng script (Dancing Script) dùng CÙNG ngôn ngữ đang chọn:
EN "Every doll carries a story." · VI "Mỗi búp bê, một câu chuyện." Chỉ tên riêng/thuật ngữ văn hoá (Nàng Tấm, Quan họ, áo tứ thân,
nón quai thao, tên tỉnh) được giữ tiếng Việt trong bản EN — kèm tên tiếng Anh khi là món đồ (vd "Quai thao hat (nón quai thao)").
Chuỗi `[CẦN XÁC NHẬN]` KHÔNG BAO GIỜ hiện cho khách: để rỗng, component ẩn khối đó.
Tên riêng giữ dấu ở cả hai ngôn ngữ: Nàng Tấm, Quan họ, áo tứ thân, nón quai thao, Tháp Rùa.

## 8. Dữ liệu cần chủ dự án xác nhận — giá trị tạm để agent dùng

| # | Mục | Giá trị tạm trong seed/fallback | Hiển thị khi chưa có |
|---|---|---|---|
| 1 | Giá Nàng Tấm | `null` | "Price on request" |
| 2 | Chiều cao / cân nặng | `null` | Ẩn dòng |
| 3 | Trong hộp gồm gì | `[búp bê Nàng Tấm, nón quai thao, hoa sen móc len, hộp quà Nàng Tấm có cửa sổ]` (khớp ảnh sản phẩm hoàn chỉnh) + cờ `// CẦN XÁC NHẬN: có kèm nón lá?` | Hiện danh sách tạm |
| 4 | Chất liệu | "Organic yarn" / "Len hữu cơ" (theo hộp) | — |
| 5 | Bảo quản | `null` | Ẩn dòng |
| 6 | Chữ trên con dấu | "QUAN HỌ" | — |
| 7 | Mô tả từng món trang phục (mục 5) | Chỉ tên món, không câu giải thích | Chỉ hiện tên |
| 8 | Có hiện khối "More dolls are on the way" | Có | — |
| 9 | Ẩn sản phẩm không phải búp bê trên trang này | Ẩn | — |
| 10 | Nàng Tấm thay "Búp Bê Thăng Long" trong seed (cùng id) | Thay | — |

Agent KHÔNG được tự điền giá trị thật cho các mục này. Chủ dự án nhập qua trang Admin (P03).

## 9. Mô hình dữ liệu (backend)

`products` — thêm cột (tất cả nullable, trừ ghi chú):

| Thuộc tính C# | Cột | Kiểu | Ghi chú |
|---|---|---|---|
| `Slug` | `slug` | varchar(80) | unique (lọc `slug IS NOT NULL`), `^[a-z0-9]+(-[a-z0-9]+)*$` |
| `NameVi` | `name_vi` | varchar(120) | `Name` hiện có = tên dùng chung/EN |
| `SubtitleEn` / `SubtitleVi` | `subtitle_en` / `subtitle_vi` | varchar(160) | |
| `DescriptionVi` | `description_vi` | text | `Description` hiện có = EN |
| `StoryEn` / `StoryVi` | `story_en` / `story_vi` | text | |
| `OutfitEn` / `OutfitVi` | `outfit_en` / `outfit_vi` | jsonb | mảng `{ "name": "Nón quai thao", "note": "..." }` |
| `Accessories` | `accessories` | jsonb | mảng `{ "en": "...", "vi": "..." }` |
| `StampText` | `stamp_text` | varchar(24) | |
| `HeightCm` | `height_cm` | numeric(5,1) | |
| `WeightGrams` | `weight_grams` | int | |
| `CareEn` / `CareVi` | `care_en` / `care_vi` | text | |
| `MaterialVi` | `material_vi` | varchar(120) | `Material` hiện có = EN |

Bảng mới `product_images`: `id uuid (Guid.CreateVersion7)`, `product_id uuid FK → products(id) ON DELETE CASCADE`,
`url text NOT NULL`, `alt_en varchar(200) NOT NULL`, `alt_vi varchar(200) NOT NULL`, `caption_en varchar(120)`,
`caption_vi varchar(120)`, `sort_order int NOT NULL DEFAULT 0`, `created_at timestamptz`. Index `(product_id, sort_order)`.
`products.image_url` giữ lại làm ảnh bìa (tương thích ngược).

API công khai (không cần đăng nhập):
- `GET /api/v1/collections` — giữ mọi trường cũ của `CollectionItemDto`, THÊM: `slug`, `nameVi`, `subtitleEn`,
  `subtitleVi`, `stampText`, `secondaryImage` (ảnh sort_order thứ 2, hoặc null), `isHighlight`.
- `GET /api/v1/collections/{slug}` — `ProductDetailDto`: mọi trường trên + `descriptionVi`, `storyEn/Vi`,
  `outfitEn/Vi`, `accessories`, `heightCm`, `weightGrams`, `careEn/Vi`, `materialVi`,
  `images: [{ url, altEn, altVi, captionEn, captionVi }]` (đã sắp theo sort_order; nếu rỗng mà có `image_url`
  thì trả 1 phần tử từ `image_url`). 404 `{ message }` nếu không có hoặc đã xoá mềm.

## 10. Chuyển động (chỉ những thứ sau)
- Featured/Detail: HeritageStamp "đóng" (scale 1.15→1, 200ms) khi vào khung nhìn lần đầu.
- DollCard: `card-lift`, crossfade ảnh phụ 400ms.
- Gallery: crossfade 400ms; Lightbox mở fade+scale .96→1 250ms.
- Section: `data-reveal` như trang chủ.
- Đổi danh sách ↔ chi tiết: `.screen-enter`.
- `prefers-reduced-motion`: tắt hết, đổi ảnh tức thì.

## 11. Chất lượng
- 375 / 768 / 1280px không cuộn ngang. Vùng bấm ≥ 44px. Focus nhìn thấy (outline 2px `hong-sen`).
- Alt ảnh mô tả thật, theo ngôn ngữ đang chọn (vd EN "Nàng Tấm doll wearing a flat quai thao hat, holding a pink lotus").
- LCP ảnh chính < 2.5s trên 4G: ảnh webp ≤ 150KB, có `width/height`, `sizes` hợp lý.
- Lighthouse Accessibility ≥ 90 cho cả danh sách và chi tiết.
- Không còn chuỗi giá kiểu "850k VND" — mọi giá qua `displayVnd`.
