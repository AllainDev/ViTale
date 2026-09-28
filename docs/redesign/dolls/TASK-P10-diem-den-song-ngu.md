# TASK-P10 — Hộ chiếu AI song ngữ: tên điểm check-in, chương truyện, voucher

## Vì sao
P09 (FINDINGS F7) phát hiện: dữ liệu của Hộ chiếu AI chỉ có MỘT ngôn ngữ, không đổi theo nút EN/VI:
- 32 điểm check-in: phần lớn tên tiếng Anh ("Hoan Kiem Lake", "Temple of Literature"…) ⇒ chế độ VI vẫn hiện tiếng Anh;
  một số tên trộn/tiếng Việt ("Bến Thành Market", "Trường ĐH FPT") ⇒ chế độ EN hiện tiếng Việt.
- 3 chương truyện (`story_chapters.title`): chỉ tiếng Anh ("The Legend of Sword Lake"…).
- Voucher đối tác: tiêu đề/mô tả chỉ tiếng Anh ("15% off at …").
Quy tắc (DOLLS-BRIEF, P09): ngoài trang chủ, KHÔNG trộn Anh/Việt; chỉ tên riêng được giữ tiếng Việt.

## Đọc trước
`AGENTS.md` (quy ước: `HasColumnName` snake_case, Application không tham chiếu EF, `Guid.CreateVersion7()`),
`DOLLS-BRIEF.md` mục 7, `P09-REPORT.md`, `FINDINGS.md` F7.

## Nguyên tắc dữ liệu
- Cột hiện có (`name`, `title`, …) = bản **tiếng Anh**. Thêm cột `*_vi` (nullable) = bản **tiếng Việt**.
- API trả CẢ HAI trường (`name` + `nameVi`); frontend chọn bằng `pickLang(en, vi, language)` (thiếu bản nào dùng bản còn lại).
- Không đổi tên/xoá cột cũ, không đổi id (user_stamps, tokens đang trỏ tới).
- Tên riêng trong bản EN dùng dạng không dấu quen thuộc với khách + giữ tiếng Việt cho tên thuần Việt khi không có tên Anh phổ biến.

## Bảng tên (seed) — agent dùng ĐÚNG bảng này, không tự dịch thêm

### Hà Nội
| id | EN (`name`) | VI (`name_vi`) |
|---|---|---|
| CheckpointIds[0] | Hoan Kiem Lake | Hồ Hoàn Kiếm |
| CheckpointIds[1] | Dong Xuan Market | Chợ Đồng Xuân |
| CheckpointIds[2] | St. Joseph's Cathedral | Nhà thờ Lớn Hà Nội |
| CheckpointIds[3] | Temple of Literature | Văn Miếu – Quốc Tử Giám |
| CheckpointIds[4] | Ho Chi Minh Mausoleum | Lăng Chủ tịch Hồ Chí Minh |
| CheckpointIds[5] | One Pillar Pagoda | Chùa Một Cột |
| CheckpointIds[6] | Hoa Lo Prison Museum | Di tích Nhà tù Hỏa Lò |
| CheckpointIds[7] | National Museum of History | Bảo tàng Lịch sử Quốc gia |
| CheckpointIds[8] | Vietnam Museum of Ethnology | Bảo tàng Dân tộc học Việt Nam |
| CheckpointIds[9] | Long Bien Bridge | Cầu Long Biên |
| CheckpointIds[10] | Bach Ma Temple | Đền Bạch Mã |
| CheckpointIds[11] | Quan Thanh Temple | Đền Quán Thánh |
| CheckpointIds[12] | Tran Quoc Pagoda | Chùa Trấn Quốc |
| CheckpointIds[13] | West Lake | Hồ Tây |
| CheckpointIds[14] | Hanoi Opera House | Nhà hát Lớn Hà Nội |
| 44444444-…-0002 | FPT University Hanoi | Trường Đại học FPT Hà Nội |

### TP. Hồ Chí Minh
| id | EN | VI |
|---|---|---|
| HcmCheckpointIds[0] | Ben Thanh Market | Chợ Bến Thành |
| HcmCheckpointIds[1] | Independence Palace | Dinh Độc Lập |
| HcmCheckpointIds[2] | War Remnants Museum | Bảo tàng Chứng tích Chiến tranh |
| HcmCheckpointIds[3] | Saigon Notre-Dame Cathedral | Nhà thờ Đức Bà Sài Gòn |
| HcmCheckpointIds[4] | Jade Emperor Pagoda | Chùa Ngọc Hoàng |
| HcmCheckpointIds[5] | Bui Vien Walking Street | Phố đi bộ Bùi Viện |
| HcmCheckpointIds[6] | Bitexco Financial Tower | Tòa tháp Bitexco |
| HcmCheckpointIds[7] | Cu Chi Tunnels | Địa đạo Củ Chi |

### Đà Nẵng
| id | EN | VI |
|---|---|---|
| DaNangCheckpointIds[0] | Dragon Bridge | Cầu Rồng |
| DaNangCheckpointIds[1] | Marble Mountains | Ngũ Hành Sơn |
| DaNangCheckpointIds[2] | My Khe Beach | Bãi biển Mỹ Khê |
| DaNangCheckpointIds[3] | Han Market | Chợ Hàn |
| DaNangCheckpointIds[4] | Museum of Cham Sculpture | Bảo tàng Điêu khắc Chăm |
| DaNangCheckpointIds[5] | Ba Na Hills | Bà Nà Hills |
| DaNangCheckpointIds[6] | Son Tra Peninsula | Bán đảo Sơn Trà |
| DaNangCheckpointIds[7] | Da Nang Cathedral | Nhà thờ Chính tòa Đà Nẵng |

Ghi chú: EN "West Lake (Tay Ho)" → "West Lake"; "Reunification Palace" → "Independence Palace"; "Bến Thành Market" → "Ben Thanh Market";
"Trường ĐH FPT" → "FPT University Hanoi" (EN) — đây là đổi `name` (bản EN) có chủ đích, ghi trong báo cáo.

### Chương truyện (`story_chapters.title_vi`)
| content_key | EN (giữ) | VI |
|---|---|---|
| story.hanoi.sword_lake | The Legend of Sword Lake | Sự tích Hồ Gươm |
| story.hanoi.old_quarter | Secrets of the Old Quarter | Bí mật Phố cổ |
| story.hanoi.temple_literature | The Temple of Literature | Văn Miếu – Quốc Tử Giám |

### Voucher đối tác
Tên đối tác là tên riêng — GIỮ nguyên. Tiêu đề/mô tả voucher: thêm `title_vi`, `description_vi`:
- EN "15% off at {name}" → VI "Giảm 15% tại {name}"
- EN "Present this code to the staff. Valid for all menu items." → VI "Đưa mã này cho nhân viên. Áp dụng cho toàn bộ thực đơn."
(Nếu bảng voucher có trường khác chứa chữ khách thấy → liệt kê ở bước 0, KHÔNG tự dịch, hỏi chủ dự án.)

## Các bước

### 0. Khảo sát (ghi vào P10-REPORT.md trước khi sửa)
- Liệt kê mọi nơi hiển thị tên điểm / tiêu đề chương / voucher cho khách:
  `grep -rn "CheckpointName\|checkpointName\|\.name\b" frontend/src/components/{PassportView,RegionPanel,CheckinResultModal,AchievementsView}.tsx`,
  `Application/DTOs/Gamification/*`, `Application/DTOs/Checkpoints/*`, `Application/Services/{CheckinService,GamificationService}.cs`,
  `Infrastructure/Services/ChatToolExecutor.cs`, endpoint voucher (grep `Voucher` trong WebApi/Controllers).
- Xác nhận các bảng: `checkpoints`, `story_chapters`, `vouchers` (tên cột thật).

### 1. Domain + migration
- `Checkpoint`: thêm `string? NameVi`; mở rộng `Create(...)`/`Update(...)` với tham số `nameVi` (null = giữ, "" = xoá).
- `StoryChapter`: thêm `string? TitleVi`. `Voucher`: thêm `string? TitleVi`, `string? DescriptionVi`.
- `ApplicationDbContext`: `HasColumnName("name_vi")`, `"title_vi"`, `"description_vi"`, nullable.
- `dotnet ef migrations add AddBilingualPassportData --project Infrastructure --startup-project WebApi`.
  Đọc lại migration: chỉ được `AddColumn`. Có Drop/Rename → DỪNG.
- Test Domain: `Update(nameVi: "")` → null; `Update(nameVi: null)` giữ nguyên.

### 2. Seeder
- Upsert checkpoint hiện dùng ON CONFLICT — thêm `name_vi` vào INSERT và vào `DO UPDATE SET` theo bảng trên.
- Cập nhật `name` (EN) theo bảng CHỈ KHI giá trị hiện tại còn đúng tên seed cũ (vd `UPDATE … SET name='West Lake' WHERE id=… AND name='West Lake (Tay Ho)'`)
  ⇒ không đè tên admin đã sửa. Chạy nhiều lần vẫn an toàn.
- Chương truyện + voucher: đặt `title_vi` / `description_vi` khi đang NULL.

### 3. API (không phá trường cũ — chỉ THÊM)
- `NearbyGamificationCheckpointDto` + `NearbyCheckpointDto`: thêm `NameVi`.
- `GamificationStatusResponse.CheckpointName`, `StampUnlockResult.CheckpointName`, `UserStampInfo.CheckpointName`: thêm `CheckpointNameVi` cạnh trường cũ.
- Repository trả thêm `NameVi` (Application không tham chiếu EF — sửa projection trong Infrastructure).
- DTO chương truyện / voucher: thêm `TitleVi`, `DescriptionVi`.
- `ChatToolExecutor`: gửi cho AI cả `name` và `nameVi` (để trợ lý Nàng Tấm trả lời đúng ngôn ngữ người dùng).
- Admin: `GET/POST/PUT admin/checkpoints` nhận/trả `nameVi`.
- Test integration (WebApi.IntegrationTests): nearby checkpoints trả `nameVi = "Hồ Hoàn Kiếm"` cho Hoan Kiem Lake.

### 4. Frontend
- `lib/api.ts`: `GamificationCheckpoint.nameVi?: string | null`, các type stamp/voucher thêm trường `*Vi`.
- Hiển thị qua `pickLang` (từ `components/dolls/types.ts`, hoặc chuyển helper sang `lib/i18n.ts` rồi import lại ở dolls):
  `RegionPanel` (danh sách điểm), `PassportView` (popup câu chuyện dòng 464/486/498 — hiện đang tự viết câu VI/EN riêng, giữ nguyên
  câu nhưng tên điểm dùng `pickLang`), `CheckinResultModal`, danh sách tem đã sưu tầm, màn voucher.
- Admin checkpoints: thêm ô "Tên tiếng Việt" (admin giữ tiếng Việt).
- Jest: RegionPanel ở VI hiện "Hồ Hoàn Kiếm", ở EN hiện "Hoan Kiem Lake".

### 5. Kiểm chứng
- `dotnet build`, `dotnet test` (trừ test cần Docker nếu máy không có), `.\scripts\verify.ps1`.
- `npm run lint`, `npx tsc --noEmit`, `npx jest`.
- Chạy thật: đăng nhập `dev@vitale.vn` → Hộ chiếu AI → bấm Hà Nội: EN toàn tiếng Anh (trừ tên riêng), VI toàn tiếng Việt.
  Làm lại với TP. Hồ Chí Minh, Đà Nẵng. Quét lại bằng script kiểm tra song ngữ của P09 (`docs/redesign/dolls/P09-REPORT.md`).
- Tài khoản dev vẫn còn búp bê + tem cũ (id không đổi).

## Không được làm
- Không đổi id checkpoint / chương / voucher; không xoá cột cũ; không sửa migration cũ.
- Không tự viết thêm nội dung văn hoá/lịch sử ngoài các bảng trên.

## Commit
`feat(passport): P10 dữ liệu Hộ chiếu AI song ngữ (tên điểm, chương truyện, voucher)`

## Độ khó / effort gợi ý
Trung bình–khó · **high** (đụng Domain + migration + API + frontend + admin).

## Dừng lại
Gửi P10-REPORT.md (bước 0 + kết quả kiểm chứng), chờ xác nhận.
