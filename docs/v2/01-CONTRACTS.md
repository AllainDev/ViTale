# 01 — Hợp đồng dùng chung (DB · API · mã lỗi · khoá trình duyệt)

> Đây là "hợp đồng" giữa các task. Task backend TẠO đúng như dưới; task frontend GỌI đúng như dưới.
> Nếu một task thấy hợp đồng thiếu/sai: DỪNG, ghi `FINDINGS.md`, hỏi chủ dự án. **Không tự sửa hợp đồng.**
> Quy ước JSON: camelCase (mặc định của ASP.NET). Thời gian: ISO-8601 UTC (`2026-10-02T03:04:05Z`). Id: GUID v7.

---

## A. Định dạng lỗi (mọi endpoint, mọi task)

```json
{
  "errorCode": "TOKEN_CLAIMED_BY_OTHER",
  "error": "This QR code already belongs to another account.",
  "traceId": "00-4f2a9c1b...-01",
  "timestamp": "2026-10-02T03:04:05Z",
  "details": { "field": "token" }
}
```
- `errorCode` LUÔN có. Frontend chỉ dựa vào `errorCode` để chọn câu hiển thị (bản dịch), không hiển thị `error`.
- `error` là câu tiếng Anh ngắn cho developer, không chứa stack/SQL/tên class.
- `details` tuỳ chọn, chỉ chứa dữ liệu an toàn (vd `{ "retryAfterSeconds": 60 }`, `{ "distanceMeters": 412, "radiusMeters": 100 }`).
- Backend phát lỗi bằng cách `throw new AppException(code, status, message, details)` (V01 tạo class này trong
  `Domain/Exceptions/AppException.cs`); `ExceptionHandlingMiddleware` chuyển thành JSON trên.
- Lỗi validation của model binding (`[ApiController]` tự trả 400) cũng phải về đúng định dạng này với `VALIDATION_ERROR` (V01).

### A.1 Bảng mã lỗi
| errorCode | HTTP | Khi nào | Task tạo |
|---|---|---|---|
| `VALIDATION_ERROR` | 400 | Dữ liệu gửi lên sai | V01 |
| `NOT_FOUND` | 404 | Không thấy tài nguyên | V01 |
| `CONFLICT` | 409 | Xung đột chung | V01 |
| `UNAUTHORIZED` | 401 | Khách chưa đăng nhập (API user) | có sẵn |
| `FORBIDDEN` | 403 | Không có quyền (chung) | V01 |
| `RATE_LIMIT_EXCEEDED` | 429 | Quá giới hạn; `details.retryAfterSeconds` | có sẵn |
| `INTERNAL_ERROR` | 500 | Lỗi không lường trước | có sẵn |
| `AI_SERVICE_UNAVAILABLE` | 503 | Nhà cung cấp AI lỗi | có sẵn |
| `STORAGE_NOT_CONFIGURED` | 503 | Thiếu cấu hình R2 khi cần upload | V01 |
| `STAFF_UNAUTHENTICATED` | 401 | Không có/hết phiên nhân viên | V04 |
| `FORBIDDEN_ROLE` | 403 | Nhân viên sai role | V04 |
| `CSRF_HEADER_MISSING` | 403 | Thiếu header `X-ViTale-Staff: 1` | V04 |
| `INVALID_CREDENTIALS` | 401 | Sai user/mật khẩu, tài khoản khoá/tắt (cố ý chung chung) | V04 |
| `CHALLENGE_EXPIRED` | 401 | Bước 2FA quá 5 phút / sai quá 5 lần | V04 |
| `INVALID_2FA_CODE` | 401 | Sai mã 2FA / mã khôi phục | V04 |
| `PASSWORD_CHANGE_REQUIRED` | 403 | Phải đổi mật khẩu trước | V04 |
| `PASSWORD_TOO_WEAK` | 400 | Mật khẩu nhân viên < 12 ký tự hoặc trùng username | V04 |
| `WRONG_CURRENT_PASSWORD` | 400 | Đổi mật khẩu: mật khẩu cũ sai | V04 |
| `STAFF_USERNAME_TAKEN` | 409 | Trùng username/email nhân viên | V15 |
| `CANNOT_MODIFY_SELF` | 409 | Tự khoá/đổi role/xoá chính mình | V15 |
| `LAST_ADMIN` | 409 | Tắt/đổi role Admin cuối cùng đang hoạt động | V15 |
| `LOGIN_REQUIRED` | 401 | Mở khoá búp bê khi chưa có tài khoản đăng ký | V10 |
| `TOKEN_INVALID` | 400 | Mã QR sai định dạng/chữ ký/không tồn tại | V10 |
| `TOKEN_CLAIMED_BY_OTHER` | 409 | Mã QR thuộc tài khoản khác | V10 |
| `TOKEN_REVOKED` | 410 | Mã đã thu hồi | V10 |
| `TOKEN_EXPIRED` | 410 | Mã hết hạn | V10 |
| `DOLL_NOT_READY` | 409 | Búp bê của mã chưa có model 3D | V10 |
| `DOLL_NOT_OWNED` | 403 | Chọn búp bê mình không sở hữu | V10 |
| `DOLL_HAS_NO_MODEL` | 409 | Admin tạo mã QR khi búp bê chưa có model/chưa có file | V07 |
| `MODEL_IN_USE` | 409 | Xoá model đang gắn búp bê / gắn model đã thuộc búp bê khác | V07 |
| `MODEL_FILE_INVALID` | 400 | File không phải GLB hợp lệ | V08 |
| `MODEL_FILE_TOO_LARGE` | 400 | > 50 MB | V08 |
| `INVALID_COORDS` | 400 | Toạ độ ngoài phạm vi | có sẵn |
| `GPS_INACCURATE` | 422 | Độ chính xác GPS kém hơn 150 m; `details.accuracyMeters` | V18 |
| `OUT_OF_RANGE` | 404 | Ngoài bán kính; `details.distanceMeters`, `details.radiusMeters` | có sẵn (V18 sửa details) |
| `MOVING_TOO_FAST` | 422 | Di chuyển > 300 km/h so với lần check-in trước | V18 |
| `ALREADY_COMPLETED` | 409 | Đã nhận đủ thưởng | có sẵn |
| `NO_XP_AVAILABLE` | 409 | Đã check-in, không còn thưởng | có sẵn |
| `REQUEST_INVALID_TRANSITION` | 409 | Đổi trạng thái phiếu sai luồng | V13 |
| `AUTH_INVALID_CREDENTIALS` | 401 | Khách đăng nhập sai email/mật khẩu, hoặc tài khoản đã xoá | V20 |
| `AUTH_ACCOUNT_LOCKED` | 403 | Tài khoản khách bị khoá | V20 |
| `AUTH_EMAIL_NOT_VERIFIED` | 403 | Chưa xác minh email | V20 |
| `AUTH_EMAIL_TAKEN` | 409 | Đăng ký trùng email | V20 |
| `AUTH_TOKEN_INVALID` | 400 | Link xác minh/đặt lại mật khẩu sai hoặc hết hạn | V20 |
| `USER_EMAIL_TAKEN` | 409 | Admin tạo/sửa user trùng email | V15 |
| `USER_ALREADY_VERIFIED` | 409 | Xác thực lại user đã xác thực | V15 |
| `USER_DELETED` | 409 | Thao tác trên user đã xoá mềm (trừ restore) | V15 |

---

## B. Cơ sở dữ liệu (tên bảng/cột snake_case, cấu hình bằng `HasColumnName` trong `ApplicationDbContext`)

### B.1 `app_error_logs` (V01)
| cột | kiểu | ghi chú |
|---|---|---|
| id | uuid PK | `Guid.CreateVersion7()`, `ValueGeneratedNever` |
| trace_id | text not null | index |
| source | text not null | `server` \| `client` |
| level | text not null | `Error` \| `Warning` \| `Fatal` |
| method | text null | |
| path | text null | không kèm query string |
| status_code | int null | |
| error_code | text null | |
| exception_type | text null | |
| message | text not null | cắt 2.000 ký tự |
| stack | text null | cắt 8.000 ký tự |
| actor | text null | `traveler:{guid}` \| `staff:{guid}` \| null |
| user_agent | text null | cắt 512 |
| created_at | timestamptz not null | index giảm dần |

### B.2 `admin_users` — mở rộng (V03). Giữ tên bảng/entity `AdminUser` = "nhân viên"
| cột mới | kiểu | mặc định |
|---|---|---|
| role | text not null | `'Admin'`; check `role in ('Admin','Manager')` |
| display_name | text not null | `''` (migration: = username) |
| email | text null | unique (lower) khi not null |
| is_active | bool not null | true |
| must_change_password | bool not null | false (migration: TRUE cho mọi dòng cũ) |
| failed_login_count | int not null | 0 |
| lockout_until | timestamptz null | |
| totp_secret_enc | text null | bí mật TOTP đã mã hoá AES-GCM (`v1.` + base64) |
| totp_enabled_at | timestamptz null | null = chưa đăng ký 2FA |
| totp_last_step | bigint null | bước TOTP dùng gần nhất (chống dùng lại) |
| last_login_at | timestamptz null | |
| password_changed_at | timestamptz null | |
| updated_at | timestamptz not null | now() |
Unique index `username` (đã có hoặc thêm).

### B.3 `staff_recovery_codes` (V03)
id uuid PK · staff_id uuid FK→admin_users ON DELETE CASCADE · code_hash text not null (SHA-256 hex của mã đã chuẩn hoá) · used_at timestamptz null · created_at.

### B.4 `staff_sessions` (V03)
id uuid PK · staff_id uuid FK CASCADE · token_hash text not null UNIQUE (SHA-256 hex) · created_at · last_seen_at · expires_at (tuyệt đối) ·
ip text null · user_agent text null · revoked_at timestamptz null · revoke_reason text null. Index (staff_id), (expires_at).

### B.5 `staff_audit_logs` (V03)
id uuid PK · staff_id uuid null (không FK, giữ log khi xoá nhân viên) · staff_username text null · action text not null ·
entity_type text null · entity_id text null · summary text null (≤ 2.000) · success bool not null · ip text null · user_agent text null · created_at. Index (created_at desc), (staff_id), (action).

Giá trị `action` cố định (hằng số `StaffAuditActions` trong Domain): `login.password_ok`, `login.failed`, `login.locked`, `login.2fa_ok`,
`login.2fa_failed`, `login.2fa_enrolled`, `logout`, `password.changed`, `session.revoked`, `recovery.regenerated`, `recovery.used`,
`staff.created`, `staff.updated`, `staff.password_reset`, `staff.2fa_reset`, `user.created`, `user.updated`, `user.locked`, `user.unlocked`,
`user.deleted`, `user.restored`, `user.anonymized`, `user.verified`, `user.sessions_revoked`, `user.reset_sent`, `user.verification_sent`,
`user.doll_detached`, `product.created`, `product.updated`, `product.deleted`, `model.created`, `model.updated`, `model.deleted`,
`model.file_uploaded`, `doll.model_linked`, `tokens.generated`, `token.revoked`, `region.*`, `checkpoint.*`, `request.status`, `request.assigned`, `request.note`.

### B.6 `characters` (model 3D) — sửa (V07)
- BỎ `product_id` (sau khi chép sang `products.model_id` nếu `model_id` đang null).
- THÊM: `model_key` text null (key R2) · `model_size_bytes` bigint null · `model_uploaded_at` timestamptz null ·
  `model_scale` double precision not null default 2.0 · `model_position_y` double precision not null default -1.2 ·
  `updated_at` timestamptz not null default now().
- Model "có file" ⇔ `model_url` khác rỗng.

### B.7 `doll_tokens` — sửa (V07)
THÊM: `revoked_at` timestamptz null · `revoke_reason` text null · `batch_label` text null · `created_by_staff_id` uuid null.
Migration dữ liệu: dòng có `is_used = true AND user_id IS NULL` ⇒ `revoked_at = coalesce(used_at, now())`, `revoke_reason = 'legacy'`.
Trạng thái tính (KHÔNG lưu cột): `Revoked` nếu revoked_at ≠ null → `Claimed` nếu user_id ≠ null → `Expired` nếu expires_at ≤ now → `Available`.

### B.8 `travelers` — thêm (V10)
`active_doll_id` uuid null (FK → products.id ON DELETE SET NULL).

### B.9 `regions` — thêm (V21)
`province_code` text null — đúng `id` trong `frontend/src/data/vietnam-provinces-2025.json` (vd `HN`, `HCM`, `DN`). Seed: "Hà Nội"→`HN`.
(V21 seed `HN`, `HCM`, `DN`; khu vực khác Manager chọn trong admin.)

### B.10 `customer_requests` (V13)
| cột | kiểu | ghi chú |
|---|---|---|
| id | uuid PK | |
| code | text not null UNIQUE | `VT-` + 6 ký tự Crockford base32 (không I L O U) |
| type | text not null | `Order` \| `ProductQuestion` \| `AccountSupport` \| `Other` |
| status | text not null | xem D7 |
| name | text not null | ≤ 100 |
| email | text not null | ≤ 254, lowercase |
| phone | text null | ≤ 32 |
| contact_channel | text not null | `email` \| `phone` \| `whatsapp` \| `zalo` |
| language | text not null | `en` \| `vi` |
| message | text not null | 10–4.000 |
| product_id | uuid null | FK products SET NULL |
| quantity | int null | Order: 1–50 |
| delivery_place | text null | Order: ≤ 300 |
| desired_date | date null | Order: ≥ hôm nay (giờ VN) |
| account_email | text null | AccountSupport |
| traveler_id | uuid null | người gửi nếu đã đăng nhập |
| assignee_staff_id | uuid null | |
| created_at, updated_at | timestamptz | |
| closed_at | timestamptz null | khi vào trạng thái kết thúc |
Index (type, status, created_at desc), (assignee_staff_id).

### B.11 `customer_request_events` (V13)
id uuid PK · request_id uuid FK CASCADE · staff_id uuid null · kind text (`created` \| `status` \| `assigned` \| `note` \| `email`) ·
from_status text null · to_status text null · body text null (≤ 4.000) · created_at. Index (request_id, created_at).

### B.12 `passport_accounts` — thêm (V15)
`lock_reason` text null · `locked_at` timestamptz null · `deleted_at` timestamptz null · `anonymized_at` timestamptz null.
Xoá mềm = `deleted_at` ≠ null + `is_locked = true`. Đăng nhập của tài khoản đã xoá trả lỗi như sai mật khẩu.

---

## C. API nhân viên — tiền tố `/api/v1/admin`

Chung: cookie `vitale_staff`; request không phải GET phải có `X-ViTale-Staff: 1`; frontend luôn `credentials: 'include'`.

### C.1 Đăng nhập (V04) — `StaffAuthController`, route `api/v1/admin/auth`
| Method & path | Body | Trả về |
|---|---|---|
| POST `login` | `{ "username", "password" }` | `200 { "step": "totp", "challengeId" }` hoặc `200 { "step": "enroll", "challengeId", "otpauthUri", "secret" }` |
| POST `totp` | `{ "challengeId", "code" }` (6 số, HOẶC mã khôi phục `XXXXX-XXXXX`) | `200 StaffMe` + Set-Cookie |
| POST `enroll` | `{ "challengeId", "code" }` | `200 { "me": StaffMe, "recoveryCodes": ["XXXXX-XXXXX", … 10] }` + Set-Cookie |
| POST `logout` | — | 204, xoá cookie |
| GET `me` | — | `200 StaffMe` |
| POST `change-password` | `{ "currentPassword", "newPassword" }` | 204; thu hồi mọi phiên KHÁC của mình |
| GET `sessions` | — | `200 [{ "id", "createdAt", "lastSeenAt", "expiresAt", "ip", "userAgent", "isCurrent" }]` (chỉ phiên còn hiệu lực) |
| DELETE `sessions/{id}` | — | 204 (chỉ phiên của mình) |
| POST `recovery-codes` | `{ "code" }` (mã TOTP hiện tại) | `200 { "recoveryCodes": [...] }` (huỷ bộ cũ) |

`StaffMe` = `{ "id", "username", "displayName", "email", "role": "Admin"|"Manager", "mustChangePassword": bool, "totpEnabled": bool, "sessionExpiresAt" }`

Khi `mustChangePassword = true`: mọi endpoint nhân viên khác trả 403 `PASSWORD_CHANGE_REQUIRED`, trừ `me`, `logout`, `change-password`.

### C.2 Role `Admin` (kỹ thuật)
**Người dùng** (V15) — route `api/v1/admin/users`
| Method & path | Ghi chú |
|---|---|
| GET `?search=&status=active\|locked\|deleted\|unverified&provider=email\|google\|facebook&hasDoll=true\|false&from=&to=&sort=createdAt\|lastLoginAt\|email&dir=asc\|desc&page=1&pageSize=20` | `{ "items": [UserListItem], "total", "page", "pageSize" }` |
| GET `{id}` | `UserDetail` |
| POST `` | `{ "email", "fullName", "sendInvite": true }` → 201 `UserDetail` (tạo tài khoản chưa xác thực, gửi email đặt mật khẩu) |
| PATCH `{id}` | `{ "fullName"?, "email"? }` (đổi email ⇒ chưa xác thực + gửi email xác thực) |
| POST `{id}/lock` | `{ "reason" }` (bắt buộc, ≤ 300) — thu hồi mọi phiên của user |
| POST `{id}/unlock` | — |
| POST `{id}/verify-email` | — |
| POST `{id}/resend-verification` | — |
| POST `{id}/send-password-reset` | — |
| POST `{id}/revoke-sessions` | — |
| DELETE `{id}` | xoá mềm (khoá + đánh dấu `deleted_at`) |
| POST `{id}/restore` | |
| POST `{id}/anonymize` | `{ "confirm": "XOA VINH VIEN" }` — xoá thông tin cá nhân, giữ số liệu |
| DELETE `{id}/dolls/{tokenId}` | `{ "reason" }` trong body — gỡ búp bê khỏi user (mã về `Revoked`) |
| GET `export.csv?…cùng bộ lọc` | CSV UTF-8 có BOM |

`UserListItem` = `{ "id", "email", "fullName", "provider": "email"|"google"|"facebook", "isEmailVerified", "isLocked", "isDeleted", "dollCount", "createdAt", "lastLoginAt" }`
`UserDetail` = UserListItem + `{ "lockReason", "travelerId", "xp", "level", "stampCount", "checkinCount", "activeSessionCount", "dolls": [{ "tokenId", "productId", "name", "claimedAt" }], "requests": [{ "id", "code", "type", "status", "createdAt" }] }`
**Không bao giờ** trả `passwordHash`, token xác thực/đặt lại mật khẩu (lỗi hiện tại ở `GET /admin/accounts`).

**Nhân viên** (V15) — route `api/v1/admin/staff`
| Method & path | Ghi chú |
|---|---|
| GET `` | `[StaffListItem]` |
| POST `` | `{ "username", "displayName", "email"?, "role" }` → 201 `{ "staff": StaffListItem, "temporaryPassword" }` (hiện 1 lần) |
| PATCH `{id}` | `{ "displayName"?, "email"?, "role"?, "isActive"? }` |
| POST `{id}/reset-password` | → `{ "temporaryPassword" }`, bật must_change_password, thu hồi phiên |
| POST `{id}/reset-2fa` | xoá TOTP + mã khôi phục, thu hồi phiên |
| POST `{id}/unlock` | xoá lockout |
| GET `{id}/sessions` / POST `{id}/revoke-sessions` | |

`StaffListItem` = `{ "id", "username", "displayName", "email", "role", "isActive", "totpEnabled", "mustChangePassword", "isLockedOut", "lastLoginAt", "createdAt" }`

**Hệ thống** (V17) — route `api/v1/admin/system`
GET `health` → `{ "status": "ok"|"degraded", "checks": { "database": {...}, "storage": {...}, "email": {...}, "ai": {...} }, "version", "uptimeSeconds", "errorsLast24h" }`
GET `errors?traceId=&source=&from=&to=&page=&pageSize=` · GET `errors/{id}` · GET `audit?staffId=&action=&from=&to=&page=&pageSize=`

### C.3 Role `Manager` (kinh doanh)
**Sản phẩm & ảnh** — giữ nguyên các endpoint hiện có: `products`, `products/{id}`, `products/doll-options`, `products/{id}/images…`,
`upload-product-image`, `upload-presigned-url` (V08 bỏ đuôi `.glb/.gltf` khỏi endpoint này).

**Búp bê** (V07/V09) — route `api/v1/admin/dolls`
| Method & path | Ghi chú |
|---|---|
| GET `` | `[DollAdminSummary]` = `{ "productId", "name", "nameVi", "slug", "coverImageUrl", "isDeleted", "model": { "id", "name", "hasFile" } \| null, "tokens": { "available", "claimed", "revoked", "expired" } }` — gồm cả búp bê CHƯA có model |
| GET `{productId}` | DollAdminSummary + `{ "model": ModelDto \| null }` |
| PUT `{productId}/model` | `{ "modelId": guid \| null }` |
| GET `{productId}/tokens?status=available\|claimed\|revoked\|expired&batch=&search=&page=&pageSize=` | `{ "items": [TokenDto], "total", "page", "pageSize", "batches": ["..."] }` |
| POST `{productId}/tokens` | `{ "count": 1..500, "batchLabel"? }` → `{ "batchLabel", "tokens": [TokenDto] }` |
| POST `{productId}/tokens/{tokenId}/revoke` | `{ "reason" }` |
| GET `{productId}/tokens/export.csv?batch=` | CSV: token, qrUrl, status, batchLabel, generatedAt |

`TokenDto` = `{ "id", "token", "qrUrl", "status": "Available"|"Claimed"|"Revoked"|"Expired", "batchLabel", "generatedAt", "expiresAt", "claimedAt", "ownerEmailMasked", "revokedAt", "revokeReason" }`
`ownerEmailMasked` dạng `b***@gmail.com` (Manager không có quyền xem user đầy đủ).
`qrUrl` = `{FrontendUrl}/scan#t={token}`.

**Model 3D** (V07/V08) — route `api/v1/admin/models` (thay `characters`)
| Method & path | Ghi chú |
|---|---|
| GET `?search=&page=&pageSize=` | `{ "items": [ModelDto], "total", … }` |
| GET `{id}` | ModelDto |
| POST `` | `{ "name", "description"?, "regionId"? }` → 201 ModelDto (chưa có file) |
| PUT `{id}` | `{ "name", "description"?, "regionId"?, "modelScale", "modelPositionY" }` |
| DELETE `{id}` | 409 `MODEL_IN_USE` nếu đang gắn búp bê |
| POST `{id}/upload-url` | `{ "fileName", "sizeBytes" }` → `{ "uploadUrl", "key", "contentType": "model/gltf-binary", "expiresAt" }` |
| POST `{id}/confirm-upload` | `{ "key" }` → ModelDto |

`ModelDto` = `{ "id", "name", "description", "regionId", "modelUrl", "hasFile", "modelSizeBytes", "modelUploadedAt", "modelScale", "modelPositionY", "linkedDoll": { "productId", "name" } | null, "updatedAt" }`

**Nội dung**: `regions…`, `checkpoints…` giữ endpoint hiện có; V21 thêm `provinceCode` vào DTO tạo/sửa region.

**Phiếu yêu cầu** (V13) — route `api/v1/admin/requests` (cả hai role; mỗi role chỉ thấy loại thuộc hàng đợi của mình — D7)
| Method & path | Ghi chú |
|---|---|
| GET `?type=&status=&assignee=me\|unassigned\|any&search=&page=&pageSize=` | `{ "items": [RequestListItem], "total", "counts": { "New": n, … } }` |
| GET `{id}` | RequestDetail (gồm `events`, `allowedNextStatuses`) |
| POST `{id}/assign` | `{ "staffId": guid \| null }` (null = bỏ nhận; chỉ được gán cho nhân viên cùng role) |
| POST `{id}/status` | `{ "status", "note"? }` |
| POST `{id}/notes` | `{ "body" }` |

**Thống kê** (V17) — route `api/v1/admin/reports`
GET `overview?from=&to=` → `{ "tokens": { "generated", "claimed", "claimRate" }, "claimsByDay": [{ "date", "count" }], "claimsByDoll": [{ "productId", "name", "count" }], "requests": { "byType": {…}, "byStatus": {…}, "medianFirstResponseHours" }, "checkins": { "total", "byDay": [...], "topCheckpoints": [{ "id", "name", "count" }] }, "newUsers": { "total", "byDay": [...] } }`
GET `export.csv?from=&to=&dataset=claims|requests|checkins`

---

## D. API người dùng (khách) — tiền tố `/api/v1`

| Method & path | Auth | Body | Trả về | Task |
|---|---|---|---|---|
| POST `me/dolls/claim` | tài khoản đã đăng ký | `{ "token" }` | `200 { "alreadyOwned": bool, "doll": OwnedDoll, "retroactiveBonusXp": int }` | V10 |
| GET `me/dolls` | đã đăng ký | — | `200 { "activeDollId": guid\|null, "dolls": [OwnedDoll] }` | V10 |
| PUT `me/active-doll` | đã đăng ký | `{ "productId" }` | 204 | V10 |
| POST `requests` | không cần | xem dưới | `201 { "code" }` | V13 |
| POST `client-logs` | không cần | `{ "level", "message", "stack"?, "url", "traceId"?, "errorCode"? }` | 204 | V01 |
| POST `gamification/checkin` | như cũ | như cũ (`accuracyMeters` bắt buộc từ V18) | như cũ + mã lỗi mới | V18 |

`OwnedDoll` = `{ "productId", "slug", "nameEn", "nameVi", "coverImageUrl", "claimedAt", "model": { "url", "scale", "positionY" } }`

`POST /requests` body:
```json
{ "type": "Order", "name": "Anna", "email": "anna@example.com", "phone": "+44 7700 900123",
  "contactChannel": "whatsapp", "language": "en", "message": "I'd like two dolls…",
  "productSlug": "nang-tam", "quantity": 2, "deliveryPlace": "Hotel X, Hoan Kiem, Hanoi",
  "desiredDate": "2026-10-10", "accountEmail": null, "website": "" }
```
`website` là bẫy bot (honeypot): khác rỗng ⇒ trả 201 giả, không lưu.

`/gamification/claim-doll` cũ: XOÁ ở V10 (chưa lên production).

---

## E. Khoá lưu trên trình duyệt (frontend)
| Khoá | Nơi | Nội dung | Task |
|---|---|---|---|
| `vitale:pendingClaim` | localStorage | `{ "token": "VID-…", "savedAt": 1727830000000 }` — hết hạn sau 24 h | V11 |
| `vitale_language` | localStorage | có sẵn | — |
| `vitale:askDoll` | sessionStorage | có sẵn (P07) | — |
| ~~`vitale_admin_token`~~ | ~~localStorage~~ | **XOÁ ở V06** | V06 |
| ~~`admin_session`~~ cookie JS | ~~document.cookie~~ | **XOÁ ở V06** | V06 |

## F. Biến môi trường mới
| Biến | Bắt buộc | Mô tả | Task |
|---|---|---|---|
| `STAFF_SECRET_KEY` | Có (mọi môi trường) | 32 byte base64, khoá AES-GCM mã hoá bí mật TOTP. Thiếu ⇒ API không khởi động | V04 |
| `STAFF_COOKIE_SAMESITE` | Không | `Lax` (mặc định) \| `Strict` \| `None` (khi frontend/backend khác site) | V04 |
| `ADMIN_BOOTSTRAP_USERNAME` / `ADMIN_BOOTSTRAP_PASSWORD` / `ADMIN_BOOTSTRAP_EMAIL` | Không | Tạo Admin đầu tiên khi bảng chưa có Admin hoạt động | V03 |
| `REQUESTS_NOTIFY_EMAIL` | Không | Hộp thư nhận báo phiếu mới, mặc định `vitale.vietnam@gmail.com` | V13 |
| `R2_MODEL_MAX_BYTES` | Không | mặc định 52428800 | V08 |
| `NEXT_PUBLIC_SITE_URL` | Không | URL frontend (đã có `FrontendUrl` phía backend — dùng lại cho `qrUrl`) | V11 |

## G. Hằng số dùng chung
- Phiên nhân viên: tuyệt đối 8 h, rỗi 30 phút, cập nhật `last_seen_at` tối đa 1 lần/60 s.
- Thử thách 2FA: sống 5 phút, tối đa 5 lần nhập sai. Lưu trong `IMemoryCache` (ponytail: 1 instance; nhiều instance ⇒ chuyển DB).
- Khoá đăng nhập: 5 lần sai liên tiếp ⇒ 15 phút.
- GPS: đệm độ chính xác tối đa 50 m; từ chối khi accuracy > 150 m; tốc độ tối đa 300 km/h.
- Nhật ký lỗi giữ 30 ngày; refresh token hết hạn quá 7 ngày bị xoá; phiên nhân viên hết hạn quá 30 ngày bị xoá.
