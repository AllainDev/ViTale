# TASK-V4-25 — Thêm `Permissions-Policy`, bỏ `X-XSS-Protection`

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 (Dọn dẹp) |
| Phụ thuộc | V4-08 (cùng khối header), V4-12 (`_headers`) |
| Effort | L |
| Xử lý | L5 (phần Permissions-Policy; CSP **không** làm ở đợt này) |
| Skill | `security-review` |

## 1. Mục tiêu (kiểm được)
1. Trang `vitale.com.vn`: header `Permissions-Policy: camera=(self), microphone=(self), geolocation=(self), payment=(), usb=(), serial=(), bluetooth=(), browsing-topics=()`.
2. API: `Permissions-Policy: camera=(), microphone=(), geolocation=()` (API chỉ trả JSON/âm thanh, không cần quyền nào).
3. Cả 2 nơi **bỏ** `X-XSS-Protection` (trình duyệt hiện đại đã bỏ tính năng này; giá trị `1; mode=block` từng gây lỗi rò rỉ ở trình duyệt cũ).
4. Quét QR (camera), ghi âm câu hỏi (micro), check-in GPS vẫn chạy.

## 2. Hiện trạng (đã xác minh 15/10)
- `frontend/public/_headers` khối `/*`: `X-Content-Type-Options`, `X-Frame-Options`, `X-XSS-Protection: 1; mode=block`, `Referrer-Policy` (+ HSTS từ V4-08).
- `backend/WebApi/Program.cs` middleware "Security headers" (~dòng 682–690): cùng 4 header + `X-Trace-Id` (+ HSTS từ V4-08).
- Quyền trình duyệt site đang dùng: camera (`components/QRScanner.tsx`, thư viện `html5-qrcode`), micro (`components/VoiceRecorder.tsx`), vị trí (`context/ChatContext.tsx` `navigator.geolocation`, `components/admin/content/GpsCheckButton.tsx`, `components/destinations/tabs/LocationTab.tsx`). Clipboard (`navigator.clipboard.writeText`) không cần khai báo. PayPal là chuyển trang (không dùng Payment Request API) ⇒ `payment=()` an toàn.

## 3. Phạm vi file
`frontend/public/_headers`, `backend/WebApi/Program.cs`, test header hiện có (nếu có test kiểm `X-XSS-Protection` — `grep -rn "X-XSS" backend frontend --include=*.cs --include=*.ts`), `docs/v4/PROGRESS.md`.

## 4. Các bước
1. `_headers` khối `/*`: xoá dòng `X-XSS-Protection`, thêm dòng `Permissions-Policy` mục 1.1.
2. `Program.cs`: xoá dòng `X-XSS-Protection`, thêm `ctx.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";`.
3. Sửa test đang kiểm `X-XSS-Protection` (nếu có) thành kiểm `Permissions-Policy`.

## 5. Test
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~Hardening\|FullyQualifiedName~CookieFlags"` | PASS |
| `scripts/verify.ps1` | PASS |

## 6. Kiểm chứng
| Kiểm | Mong đợi |
|---|---|
| `curl -sI https://vitale.com.vn/vi \| grep -i "permissions-policy\|x-xss"` | Có `permissions-policy`, không `x-xss-protection` |
| Tay trên điện thoại: quét QR, bấm ghi âm câu hỏi, check-in GPS | Trình duyệt vẫn hỏi quyền và chạy |

## 7. Việc chủ dự án làm tay
Deploy FE + BE; thử dòng cuối bảng 6.

## 8. Commit
`fix(security): V4-25 thêm Permissions-Policy, bỏ X-XSS-Protection`
