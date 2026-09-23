# TASK-01 — Thu hồi & xoay vòng toàn bộ secret đã lộ

| | |
|---|---|
| **Mức độ** | 🔴 CRITICAL |
| **Nhóm** | Secrets |
| **Phụ thuộc** | Không |
| **Người làm** | **CON NGƯỜI** — AI agent chỉ làm Bước 4 & 5 |
| **Ước lượng** | 45 phút |

> ⚠️ **TASK NÀY PHẢI LÀM ĐẦU TIÊN, TRƯỚC MỌI TASK KHÁC.** Repo đang PUBLIC và secret đã nằm trong git history công khai. Mỗi phút chậm trễ là thêm rủi ro.

---

## 1. Vấn đề

Repo `https://github.com/AllainDev/ViTale` **đang PUBLIC**. Các secret sau đã bị đẩy lên GitHub và còn trong lịch sử commit:

| Secret | Giá trị (một phần) | Nơi lộ |
|---|---|---|
| Gmail App Password | `qtroxjwm` (user `blablovcl@gmail.com`) | `.env.example` @ `4c90201` |
| GROQ API Key | `gsk_2KQKNCMHMgsQlRbYWeB0WGdyb3FY...` | `.env.example` @ `4c90201`, `2fb43aa`; `docs/superpowers/**` @ `639bd61`, `e77f552`; `.superpowers/sdd/workspace/**` @ `4d225ce` |
| Cloudflare R2 Secret Key | `ed1fbc7c2f1e...` | `.env` (local, chưa commit) + có thể đã lộ qua chia sẻ file |
| OAuth Google / Facebook secret | trong `.env` | chưa commit, nhưng nên xoay vòng cùng đợt |
| DB password, `JWT_SECRET`, `ADMIN_API_KEY` | trong `.env` | chưa commit |

**Xoá file hiện tại KHÔNG giải quyết được gì** — git history vẫn còn, và mọi bot quét GitHub đều đã có thể đọc được.

---

## 2. File bị ảnh hưởng

- `.env.example` (sửa nội dung)
- `.env` (chỉ đổi giá trị ở máy local — **không commit**)
- `docs/superpowers/plans/2026-07-14-hanoi-ai-guide.md`
- `docs/superpowers/specs/2026-07-14-hanoi-ai-guide-design.md`
- `.superpowers/sdd/workspace/task-19-brief.md`
- `.superpowers/sdd/workspace/task-5-report.md`
- `.gitignore`

---

## 3. Các bước thực hiện

### Bước 1 — THU HỒI (làm ngay, không chờ gì cả)

| # | Dịch vụ | Việc cần làm |
|---|---|---|
| 1.1 | Google Account (`blablovcl@gmail.com`) | https://myaccount.google.com/apppasswords → **xoá** App Password đang dùng cho SMTP → tạo cái mới |
| 1.2 | Groq Console | https://console.groq.com/keys → **Revoke** key `gsk_2KQK...` → tạo key mới |
| 1.3 | Cloudflare R2 | Dashboard → R2 → Manage API Tokens → **Roll/Delete** Access Key `167a...` → tạo cặp mới |
| 1.4 | Cloudflare API Token | Dashboard → My Profile → API Tokens → roll token |
| 1.5 | Google Cloud OAuth | Console → APIs & Services → Credentials → **Reset secret** của OAuth Client |
| 1.6 | Facebook Developers | App → Settings → Basic → **Reset** App Secret |
| 1.7 | `JWT_SECRET` | Sinh mới: `[Convert]::ToBase64String((1..48 \| % {Get-Random -Max 256}))` (PowerShell) |
| 1.8 | `ADMIN_API_KEY` | Sinh mới cùng cách |
| 1.9 | `DOLL_TOKEN_HMAC_SECRET` | Sinh mới cùng cách (xem TASK-22) |
| 1.10 | Postgres `DB_PASSWORD` | Đổi mật khẩu DB dev + prod |

⚠️ **Đổi `JWT_SECRET` sẽ làm mọi token đang lưu ở client trở nên vô hiệu.** Chấp nhận được vì dự án chưa lên prod.

### Bước 2 — Kiểm tra xem key đã bị lạm dụng chưa

- Groq Console → Usage: có spike bất thường không?
- Cloudflare R2 → Metrics: có request lạ không?
- Gmail → https://myaccount.google.com/notifications: có đăng nhập lạ không? Kiểm tra Sent folder có thư spam không.

Ghi kết quả vào `docs/fix-plan/FINDINGS.md`.

### Bước 3 — Cân nhắc: đổi repo sang PRIVATE

Nếu dự án chưa cần công khai: GitHub → Settings → General → Danger Zone → **Change visibility → Private**. Đây là cách rẻ nhất để chặn bot quét trong lúc dọn history.

### Bước 4 — Làm sạch file hiện tại (AI agent làm được)

#### 4a. `.env.example` — thay giá trị thật bằng placeholder

Mở `.env.example`, tìm **dòng 53–54**:

```env
SMTP_USERNAME=blablovcl@gmail.com
SMTP_PASSWORD=qtroxjwm
```

Thay bằng:

```env
SMTP_USERNAME=your_gmail_address@gmail.com
SMTP_PASSWORD=your_gmail_app_password_here
```

Tìm dòng `SMTP_FROM_EMAIL=blablovcl@gmail.com` → đổi thành `SMTP_FROM_EMAIL=your_gmail_address@gmail.com`.

Sau đó **quét toàn bộ `.env.example`** và đảm bảo **không dòng nào** còn giá trị thật. Quy tắc: mọi giá trị phải khớp một trong các dạng `your_xxx_here`, `CHANGE_ME_xxx`, `http://localhost:xxxx`, hoặc giá trị công khai vô hại (`smtp.gmail.com`, `587`, `southeastasia`).

Lệnh kiểm tra (PowerShell, chạy ở gốc repo):

```powershell
Select-String -Path .env.example -Pattern 'gsk_|qtrox|GOCSPX|ed1fbc|^\s*[A-Z_]+=[0-9a-f]{32,}'
```
→ Kết quả phải **rỗng**.

#### 4b. Xoá key khỏi các file docs còn trong working tree

```powershell
cd C:\Users\Admin\Desktop\ViTale
Select-String -Path docs\**\*.md, .superpowers\**\*.md -Pattern 'gsk_' -List
```

Với mỗi file tìm thấy, thay chuỗi key thật bằng `gsk_REDACTED_ROTATED_2026_09_21`.

#### 4c. Siết `.gitignore`

Mở `.gitignore`, ở cuối khối `# Environment Variables`, **thêm** các dòng sau (giữ nguyên nội dung cũ):

```gitignore
.env.prod
.env.local
*.pem
*.key
secrets/
```

### Bước 5 — Xoá secret khỏi git history

> ⚠️ Thao tác này **viết lại toàn bộ lịch sử**. Nếu có người khác đang làm trên repo, phải thông báo trước — họ sẽ cần `git fetch && git reset --hard origin/main`.

```powershell
# 1. Sao lưu trước
cd C:\Users\Admin\Desktop
Copy-Item -Recurse ViTale ViTale-backup-20260921

# 2. Cài git-filter-repo
pip install git-filter-repo

# 3. Tạo file chứa các chuỗi cần xoá
#    Thay 3 placeholder <...> bằng giá trị CŨ thật (lấy từ bản sao lưu / .env cũ).
#    KHÔNG ghi giá trị thật vào file tài liệu này — repo là PUBLIC.
cd ViTale
@"
<GMAIL_APP_PASSWORD_CU>==>REDACTED
<GROQ_API_KEY_CU_DAY_DU>==>REDACTED
<R2_SECRET_CU_64_HEX>==>REDACTED
"@ | Out-File -Encoding utf8 -NoNewline ..\secrets-to-scrub.txt

# 4. Chạy scrub
git filter-repo --replace-text ..\secrets-to-scrub.txt --force

# 5. Gắn lại remote (filter-repo tự gỡ remote)
git remote add origin https://github.com/AllainDev/ViTale.git

# 6. Đẩy lên (ép ghi đè)
git push origin --force --all
git push origin --force --tags

# 7. Xoá file tạm
Remove-Item ..\secrets-to-scrub.txt
```

Sau khi push, mở GitHub → Settings → xin GitHub xoá cache của các commit cũ (hoặc chấp nhận rằng chúng có thể còn truy cập được một thời gian qua URL trực tiếp — **đây chính là lý do Bước 1 phải làm trước**).

---

## 4. Bẫy phải tránh

- ❌ **Không** làm Bước 5 trước Bước 1. Xoá history không thu hồi được key.
- ❌ **Không** `git add .env`. Kiểm tra bằng `git status` trước mỗi commit.
- ❌ **Không** dán giá trị secret mới vào chat, log, hay file markdown nào.
- ❌ **Không** dùng `git rebase -i` để "xoá commit" — secret vẫn còn trong reflog và trên GitHub.
- ⚠️ Sau khi đổi `JWT_SECRET`, tất cả user phải đăng nhập lại. Sau khi đổi `DOLL_TOKEN_HMAC_SECRET`, **mọi QR token đã in ra sẽ không còn hợp lệ** — nếu đã in QR vật lý, cân nhắc giữ secret cũ trong danh sách "legacy secrets" để verify (không nằm trong phạm vi TASK này; ghi vào `FINDINGS.md` nếu áp dụng).

---

## 5. Rollback

- Bước 4 (sửa file): `git checkout -- .env.example .gitignore docs/`
- Bước 5 (scrub history): khôi phục từ `ViTale-backup-20260921`, rồi `git push --force`.
- Bước 1 (revoke): **không rollback được** — và cũng không nên. Key cũ đã lộ.

---

## 6. Kiểm chứng (Verify)

```powershell
cd C:\Users\Admin\Desktop\ViTale

# 1. Không còn secret trong working tree
Select-String -Path .env.example -Pattern 'gsk_|qtrox|GOCSPX|ed1fbc'
# → phải RỖNG

# 2. Không còn secret trong toàn bộ git history
git log --all -S "qtroxjwm" --oneline
git log --all -S "gsk_2KQKNCMHMgsQlRbYWeB0WGdyb3FY" --oneline
# → cả hai phải RỖNG

# 3. .env không bị track
git ls-files | Select-String "^\.env$"
# → phải RỖNG

# 4. App vẫn chạy với secret mới
cd backend
dotnet build backend.slnx
dotnet run --project WebApi
# → khởi động thành công, không có InvalidOperationException
```

Checklist thủ công:
- [ ] Gmail App Password cũ đã bị xoá (kiểm tra lại trang App Passwords)
- [ ] Groq key cũ hiển thị "revoked" trong console
- [ ] Cloudflare R2 access key cũ đã xoá
- [ ] `.env` local đã cập nhật toàn bộ giá trị mới, app chạy OK
- [ ] Đã kiểm tra usage/log xem có dấu hiệu lạm dụng

---

## 7. Commit

```
security: scrub leaked secrets from repo and tighten .gitignore

- Replace real SMTP credentials in .env.example with placeholders
- Redact leaked GROQ API key from docs/ and .superpowers/
- Add .env.prod, .env.local, *.pem, *.key, secrets/ to .gitignore

All affected credentials (Gmail app password, GROQ API key, Cloudflare R2
keys, OAuth secrets, JWT_SECRET, ADMIN_API_KEY) have been revoked and
rotated out-of-band. Git history rewritten with git-filter-repo.

Refs: CRITICAL-3, CRITICAL-4
```
