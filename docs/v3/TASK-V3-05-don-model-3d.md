# TASK-V3-05 — Dọn model 3D: bỏ model cũ, Nàng Tấm (Quan họ) lên R2

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 |
| Phụ thuộc | V3-02 |
| Effort | M |
| Xử lý | E9, D4, FINDINGS V3-011 |

## 1. Mục tiêu (kiểm được)
1. Không còn `frontend/public/models/avatar.glb`, không còn nhân vật seed dùng nó, không còn chuỗi nhắc `avatar.glb`.
2. Búp bê Nàng Tấm trỏ model trên R2 (sau khi Manager upload) ⇒ tab Model 3D hiện kích thước + ngày tải.
3. Khách thử / màn 3D mặc định dùng `NEXT_PUBLIC_DEFAULT_MODEL_URL` (URL R2), `public/models/nangtam.glb` chỉ là dự phòng khi dev offline (D4).

## 2. Hiện trạng
- `public/models/avatar.glb` (6,4 MB, cũ) và `nangtam.glb` (3,9 MB, cô gái Quan họ — model mới).
- `backend/Infrastructure/Persistence/DatabaseSeeder.cs` ~240 seed nhân vật `/models/avatar.glb`, ~256 `/models/nangtam.glb`; V-004 (v2): seeder từng ghi đè `model_url` mỗi lần khởi động — kiểm đã sửa chưa.
- `components/AvatarRenderer.tsx:22` dùng `NEXT_PUBLIC_AVATAR_MODEL_URL ?? '/models/nangtam.glb'`; `dolls/dollsFallback.ts:77`.
- Locales `missingModel` nhắc `avatar.glb`.
- Upload R2 có sẵn (V08): `ModelsController.cs`, `components/admin/dolls/ModelUploader.tsx`.

## 3. Phạm vi file
XOÁ `frontend/public/models/avatar.glb`. SỬA `DatabaseSeeder.cs`, `AvatarRenderer.tsx`, `dollsFallback.ts`, `lib/locales/en.ts`, `vi.ts`, `.env.example` (frontend). Nếu cần migration dữ liệu xoá nhân vật cũ trong DB ⇒ TẠO migration (chỉ xoá khi không búp bê nào trỏ tới).

## 4. Các bước
### Bước 0 — báo cáo (DỪNG chờ duyệt)
Bảng mọi model: file / bản ghi `characters` / key R2 · dung lượng · ai đang tham chiếu (`grep` + truy vấn DB local `docker exec vitale_db psql …`). Đề xuất cái gì xoá.
### Bước 1
1. Seeder: bỏ nhân vật `avatar.glb`; KHÔNG ghi đè `model_url` của Nàng Tấm nếu đã có (giữ URL R2 sau khi Manager upload).
2. Migration dữ liệu: xoá bản ghi nhân vật cũ nếu không búp bê nào dùng.
3. `AvatarRenderer`: đọc `NEXT_PUBLIC_DEFAULT_MODEL_URL` (D14 đã định nghĩa) trước, rồi `NEXT_PUBLIC_AVATAR_MODEL_URL`, cuối cùng `/models/nangtam.glb`. Gộp thành 1 hằng số dùng chung với `dollsFallback.ts`.
4. Locales: `missingModel` → câu chung "Không tải được mô hình 3D" (không nhắc tên file).
5. Xoá `avatar.glb`.

## 5. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `grep -rn "avatar.glb" frontend/src backend --include=*.ts --include=*.tsx --include=*.cs \| grep -v Migrations` | rỗng |
| build + test | PASS |
| Local: mở màn 3D | model Quan họ hiện, nói (khẩu hình) + vẫy tay chạy |

## 6. Commit
`chore(models): V3-05 bỏ model cũ avatar.glb, Nàng Tấm dùng model R2`

## 7. Việc chủ dự án
1. Admin → Model 3D → upload `frontend/public/models/nangtam.glb` → gắn cho búp bê Nàng Tấm → tab Model 3D phải hiện kích thước + ngày tải.
2. Copy URL R2 của model → đặt `NEXT_PUBLIC_DEFAULT_MODEL_URL` trên Cloudflare Pages → deploy lại.
