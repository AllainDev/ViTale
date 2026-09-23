# TASK-22 — `DollToken:HmacSecret` bắt buộc từ biến môi trường

| | |
|---|---|
| **Mức độ** | 🟡 MEDIUM |
| **Nhóm** | Config |
| **Phụ thuộc** | Không |
| **Ước lượng** | 30 phút |

---

## 1. Vấn đề

`backend/WebApi/appsettings.json` dòng 10–12:

```json
  "DollToken": {
    "HmacSecret": "CHANGE-ME-IN-PRODUCTION-this-must-be-at-least-32-bytes-long-random-string"
  }
```

`appsettings.json` **được commit vào git** và repo đang PUBLIC. Đây là secret ký HMAC cho **mọi QR token của búp bê**.

`Infrastructure/Services/TokenService.cs` dòng 54–59 đọc theo thứ tự:
```csharp
        _hmacSecret = configuration["DollToken:HmacSecret"]          // ← appsettings.json ĐỨNG TRƯỚC
                    ?? Environment.GetEnvironmentVariable("DOLL_TOKEN_HMAC_SECRET")
                    ?? configuration["DOLL_TOKEN_HMAC_SECRET"]
                    ?? throw new InvalidOperationException(...);
```

Vì `appsettings.json` luôn có giá trị, `?? Environment.GetEnvironmentVariable(...)` **không bao giờ được chạy tới**. Kết quả: triển khai production mà quên cấu hình ⇒ hệ thống vẫn khởi động bình thường và **ký token bằng secret công khai trên GitHub**. Bất kỳ ai cũng giả mạo được QR búp bê.

Ứng dụng **fail-open** đúng vào chỗ đáng lẽ phải **fail-closed**.

---

## 2. File bị ảnh hưởng

- `backend/WebApi/appsettings.json`
- `backend/WebApi/appsettings.Development.json`
- `backend/Infrastructure/Services/TokenService.cs`
- `.env.example`
- `docker-compose.yml` (đã thêm ở TASK-11 — kiểm tra lại)

---

## 3. Các bước thực hiện

### Bước 3.1 — Xoá secret khỏi `appsettings.json`

**BEFORE**:
```json
  "AllowedHosts": "*",
  "DollToken": {
    "HmacSecret": "CHANGE-ME-IN-PRODUCTION-this-must-be-at-least-32-bytes-long-random-string"
  },
  "Serilog": {
```

**AFTER**:
```json
  "AllowedHosts": "*",
  "Serilog": {
```

> **Xoá hẳn cả khối** thay vì để chuỗi rỗng. Chuỗi rỗng `""` vẫn là một giá trị và vẫn đứng trước biến môi trường trong chuỗi `??`.

### Bước 3.2 — Cho phép giá trị dev trong `appsettings.Development.json`

Mở `backend/WebApi/appsettings.Development.json`. File này **đã nằm trong `.gitignore`** (dòng 14), nên đặt giá trị dev ở đây là an toàn.

Thêm vào file (giữ nguyên nội dung sẵn có):
```json
{
  "DollToken": {
    "HmacSecret": "dev-only-hmac-secret-do-not-use-in-production-at-least-32-bytes"
  }
}
```

> Nếu file chưa tồn tại thì tạo mới. Xác nhận nó bị git bỏ qua:
> ```powershell
> git check-ignore -v backend/WebApi/appsettings.Development.json
> # → phải in ra dòng khớp với .gitignore
> ```

### Bước 3.3 — Sửa thứ tự ưu tiên trong `TokenService.cs`

**BEFORE** (dòng 49–59):
```csharp
    public TokenService(ApplicationDbContext db, IConfiguration configuration)
    {
        _db = db;

        // HMAC secret: read from env / appsettings.
        // In production, set DOLL_TOKEN_HMAC_SECRET to a strong 32+ byte secret.
        _hmacSecret = configuration["DollToken:HmacSecret"]
                    ?? Environment.GetEnvironmentVariable("DOLL_TOKEN_HMAC_SECRET")
                    ?? configuration["DOLL_TOKEN_HMAC_SECRET"]
                    ?? throw new InvalidOperationException(
                        "DollToken:HmacSecret (or fallback DOLL_TOKEN_HMAC_SECRET) is not configured.");
    }
```

**AFTER**:
```csharp
    public TokenService(ApplicationDbContext db, IConfiguration configuration)
    {
        _db = db;

        // Thứ tự ưu tiên: biến môi trường TRƯỚC, cấu hình file SAU.
        // appsettings.json bị commit vào git, nên nó KHÔNG BAO GIỜ được
        // là nguồn của một secret. appsettings.Development.json nằm trong
        // .gitignore nên dùng được cho môi trường dev.
        _hmacSecret = Environment.GetEnvironmentVariable("DOLL_TOKEN_HMAC_SECRET")
                    ?? configuration["DOLL_TOKEN_HMAC_SECRET"]
                    ?? configuration["DollToken:HmacSecret"]
                    ?? throw new InvalidOperationException(
                        "DOLL_TOKEN_HMAC_SECRET is not configured. Set the environment variable " +
                        "(or DollToken:HmacSecret in appsettings.Development.json for local dev).");

        if (_hmacSecret.Length < 32)
            throw new InvalidOperationException(
                "DOLL_TOKEN_HMAC_SECRET must be at least 32 characters. " +
                $"Current length: {_hmacSecret.Length}.");

        // Chặn chính giá trị placeholder đã từng nằm trong repo công khai.
        if (_hmacSecret.StartsWith("CHANGE-ME", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "DOLL_TOKEN_HMAC_SECRET is still set to the placeholder value. " +
                "Generate a real secret before starting the application.");
    }
```

> Kiểm tra độ dài tối thiểu 32 bám theo đúng cách `JwtAuthService` kiểm tra `JWT_SECRET` (dòng 30–31) — nhất quán trong toàn hệ thống.

### Bước 3.4 — `.env.example`

Thêm vào khối `# ── ADMIN ──` (hoặc tạo khối mới):

```env
# ── DOLL TOKEN ───────────────────────────────────────────────
# Secret ký HMAC cho QR token của búp bê. Tối thiểu 32 ký tự ngẫu nhiên.
# ⚠️ ĐỔI GIÁ TRỊ NÀY = MỌI QR ĐÃ IN TRỞ NÊN VÔ HIỆU. Chỉ đổi khi thực sự cần.
# Sinh giá trị (PowerShell):
#   [Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
DOLL_TOKEN_HMAC_SECRET=CHANGE_ME_generate_a_random_48_byte_base64_value
```

### Bước 3.5 — Kiểm tra `docker-compose.yml`

TASK-11 đã thêm `DOLL_TOKEN_HMAC_SECRET: ${DOLL_TOKEN_HMAC_SECRET}` vào service `api`. Xác nhận lại:

```powershell
cd C:\Users\Admin\Desktop\ViTale
Select-String -Path docker-compose.yml -Pattern "DOLL_TOKEN_HMAC_SECRET"
# → phải CÓ
```
Nếu chưa có (do TASK-11 chưa làm), thêm vào khối `environment` của service `api`.

`docker-compose.prod.yml` dùng `env_file: .env.prod` nên chỉ cần đảm bảo biến này có trong `.env.prod` trên VPS.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Để `"HmacSecret": ""` thay vì xoá khối | Chuỗi rỗng vẫn "có giá trị", vẫn che biến môi trường | Xoá hẳn khối |
| Không đảo thứ tự `??` | Sửa `appsettings.json` mà vẫn fail-open ở chỗ khác | Bước 3.3 |
| **Đổi secret khi đã in QR** | **Mọi QR búp bê đã in trở nên vô hiệu** | Xem cảnh báo dưới |
| Đặt secret dev vào `appsettings.json` | Lại commit secret lên git | Dùng `appsettings.Development.json` |
| Quên thêm biến cho CI/test | Test dựng app sẽ ném `InvalidOperationException` | `ViTaleApiFactory` (TASK-19) đã đặt biến này |

### 🚨 CẢNH BÁO: đổi secret làm hỏng QR đã in

`TokenService` ký token bằng HMAC với secret này. Đổi secret ⇒ **mọi token đã in trên búp bê vật lý không còn verify được**.

Trước khi đổi ở môi trường có QR thật:
```powershell
docker exec -it vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) FROM doll_tokens;"
```
- Kết quả `0` hoặc chỉ toàn dữ liệu test → đổi thoải mái.
- Có token thật đã in → **DỪNG**, ghi `FINDINGS.md`, báo người dùng. Cần thiết kế cơ chế "legacy secret" (verify bằng secret cũ, ký bằng secret mới) — **nằm ngoài phạm vi TASK này**.

Ở môi trường dev hiện tại, secret công khai vẫn đang được dùng nên **bắt buộc phải đổi**, và dữ liệu dev sinh lại được.

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- backend/WebApi/appsettings.json backend/Infrastructure/Services/TokenService.cs .env.example
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Secret đã biến mất khỏi file được commit

```powershell
cd C:\Users\Admin\Desktop\ViTale
Select-String -Path backend\WebApi\appsettings.json -Pattern "HmacSecret|CHANGE-ME"
# → phải RỖNG

git check-ignore -v backend/WebApi/appsettings.Development.json
# → phải in ra dòng khớp .gitignore (file KHÔNG được commit)
```

### 6.2 App TỪ CHỐI khởi động khi thiếu secret (fail-closed)

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
Remove-Item Env:DOLL_TOKEN_HMAC_SECRET -ErrorAction SilentlyContinue

# Đổi tên tạm file Development để nó không cấp giá trị fallback
Rename-Item WebApi\appsettings.Development.json WebApi\appsettings.Development.json.bak

$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet run --project WebApi
```
KỲ VỌNG: app **không khởi động**, lỗi `DOLL_TOKEN_HMAC_SECRET is not configured.`
❌ Nếu app chạy bình thường → vẫn fail-open, TASK chưa xong.

Khôi phục:
```powershell
Rename-Item WebApi\appsettings.Development.json.bak WebApi\appsettings.Development.json
Remove-Item Env:ASPNETCORE_ENVIRONMENT
```

### 6.3 App từ chối secret quá ngắn

```powershell
$env:DOLL_TOKEN_HMAC_SECRET = "too-short"
dotnet run --project WebApi
# → "DOLL_TOKEN_HMAC_SECRET must be at least 32 characters. Current length: 9."
```

### 6.4 App từ chối giá trị placeholder

```powershell
$env:DOLL_TOKEN_HMAC_SECRET = "CHANGE-ME-IN-PRODUCTION-this-must-be-at-least-32-bytes-long-random-string"
dotnet run --project WebApi
# → "DOLL_TOKEN_HMAC_SECRET is still set to the placeholder value."
```

### 6.5 Biến môi trường thắng cấu hình file

```powershell
$env:DOLL_TOKEN_HMAC_SECRET = "env-var-wins-this-value-is-definitely-over-32-chars"
# appsettings.Development.json vẫn còn giá trị dev khác
dotnet run --project WebApi
# → khởi động OK. Nếu muốn chắc chắn, log tạm _hmacSecret.Length trong constructor:
#    giá trị phải là 51 (độ dài chuỗi env ở trên), KHÔNG phải độ dài chuỗi trong file.
#    ⚠️ XOÁ dòng log đó ngay sau khi kiểm tra — KHÔNG BAO GIỜ log secret.
```

### 6.6 Luồng QR token vẫn chạy

Với secret hợp lệ, sinh và verify một token:
```powershell
$env:DOLL_TOKEN_HMAC_SECRET = "a-real-dev-secret-that-is-at-least-32-characters-long"
dotnet test Domain.Tests/Domain.Tests.csproj --filter "FullyQualifiedName~TokenServiceTests"
# → 0 failed
```

### 6.7 Toàn bộ test + docker

```powershell
dotnet test backend.slnx
# → 0 failed (ViTaleApiFactory đã đặt sẵn biến này)

cd ..
docker compose up -d
Start-Sleep -Seconds 45
docker compose logs api --tail 30
# → "ViTale API started", KHÔNG có InvalidOperationException
```

---

## 7. Commit

```
fix(config): require the doll-token HMAC secret from the environment

appsettings.json shipped a real default for DollToken:HmacSecret and is
committed to a public repository. TokenService read that key first, so the
`?? Environment.GetEnvironmentVariable(...)` fallback was unreachable and a
deployment that forgot to configure the secret still started happily,
signing every doll QR token with a publicly known key.

- Remove the DollToken block from appsettings.json entirely (an empty string
  would still shadow the environment variable)
- Read DOLL_TOKEN_HMAC_SECRET from the environment first, then config
- Fail fast on a missing secret, one under 32 characters, or the old
  CHANGE-ME placeholder — matching how JWT_SECRET is already validated
- Keep a dev value in the gitignored appsettings.Development.json
- Document the variable in .env.example, including that rotating it
  invalidates every printed QR code

Refs: MEDIUM-4
```
