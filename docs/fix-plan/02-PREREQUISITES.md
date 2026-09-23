# 02 — MÔI TRƯỜNG CẦN CÓ TRƯỚC KHI BẮT ĐẦU

> Chạy `.\scripts\check-env.ps1` để kiểm tra tự động. Tài liệu này giải thích **vì sao** cần từng thứ.

---

## Bắt buộc

| Công cụ | Phiên bản | Dùng ở TASK | Cài từ |
|---|---|---|---|
| **.NET SDK** | **10.0** | 02–06, 08, 09, 12–19, 21, 22 | https://dotnet.microsoft.com/download/dotnet/10.0 |
| **dotnet-ef** | **9.0.6** (ghim) | 05, 09, 15, 16 | `dotnet tool install --global dotnet-ef --version 9.0.6` |
| **Docker Desktop** | bản mới, đang **chạy** | 10, 11, 16, 17, 19 + mọi bước verify chạm DB | https://www.docker.com/products/docker-desktop |
| **Node.js** | **22 LTS** | 07, 20, 23 | https://nodejs.org |
| **Git** | bất kỳ | 01 + mọi commit | đã có |

`backend/WebApi/WebApi.csproj` khai `<TargetFramework>net10.0</TargetFramework>` và repo **không có `global.json`**, nên `dotnet` sẽ tự chọn SDK mới nhất đang cài. Có .NET 9 mà không có 10 thì **không build được**.

⚠️ `dotnet-ef` phải là **9.0.6**, khớp với `Microsoft.EntityFrameworkCore` 9.0.6 trong `Infrastructure.csproj`. Bản 10.x có thể sinh migration lệch định dạng với model snapshot hiện có.

---

## Chỉ cần cho một vài TASK

| Công cụ | TASK | Ghi chú |
|---|---|---|
| **PowerShell 7** (`pwsh`) | 09 | `scripts/migrate.ps1` dùng cú pháp PS7. Windows PowerShell 5.1 vẫn chạy được phần lớn lệnh trong plan, nhưng nên cài PS7: `winget install Microsoft.PowerShell` |
| **Python + git-filter-repo** | 01 (bước xoá secret khỏi git history) | `pip install git-filter-repo` |
| **Trình duyệt Playwright** | 20 | `cd frontend; npx playwright install` — tải ~400MB, làm trước cho đỡ chờ |

---

## KHÔNG cần cài

| Thứ | Vì sao |
|---|---|
| **PostgreSQL / psql** trên máy | Mọi lệnh DB trong plan đều đi qua container: `docker exec -it vitale_db psql -U postgres -d vitale_db -c "..."` |
| **PostGIS** riêng | Nằm trong image `postgis/postgis:16-3.4-alpine` |
| **Postgres riêng cho test** | TASK-17 và 19 dùng Testcontainers, tự dựng container riêng mỗi lần chạy |

---

## Chuẩn bị `.env` trước khi chạy

`Program.cs` kiểm tra và **từ chối khởi động** nếu thiếu. Sau TASK-22 còn thêm một biến nữa.

Tối thiểu phải có trong `C:\Users\Admin\Desktop\ViTale\.env`:

```env
DB_CONNECTION_STRING=Host=localhost;Port=5432;Database=vitale_db;Username=postgres;Password=vitale_dev_password
JWT_SECRET=<ít nhất 32 ký tự ngẫu nhiên>
DOLL_TOKEN_HMAC_SECRET=<ít nhất 32 ký tự ngẫu nhiên>

# Cần ÍT NHẤT MỘT nhà cung cấp AI. Dự án đang dùng MiniMax.
MINIMAX_API_KEY=<key MiniMax của bạn>
MINIMAX_BASE_URL=https://api.minimax.io/v1
MINIMAX_MODEL=MiniMax-M2.5
MINIMAX_SUPPORTS_TOOLS=false
```

⚠️ **Provider MiniMax trong repo đang hỏng** — nó gọi `/v1/v1/chat/completions` nên mọi request đều 404.
Phải làm `TASK-00-minimax-provider.md` trước khi bất kỳ bước verify nào chạm `/chat/message`.
`check-env.ps1` sẽ báo FAIL nếu lỗi này chưa được sửa.

Không đặt `GROQ_API_KEYS` nếu chỉ test bằng MiniMax — và tuyệt đối không nạp lại key Groq cũ đã lộ.

Sinh secret (PowerShell):
```powershell
[Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
```

> ⚠️ Đây là lý do **TASK-01 phải làm trước tiên**: key Groq cũ đã lộ công khai, đừng nạp lại vào `.env`.

---

## Trình tự khởi động môi trường (làm một lần mỗi ngày)

```powershell
cd C:\Users\Admin\Desktop\ViTale

# 1. Database
docker compose up -d db
Start-Sleep -Seconds 12
docker compose ps        # vitale_db phải "healthy"

# 2. Backend (cửa sổ riêng, để chạy nền)
cd backend
dotnet run --project WebApi
# chờ log "ViTale API started"

# 3. Frontend (cửa sổ thứ ba)
cd C:\Users\Admin\Desktop\ViTale\frontend
npm install       # chỉ lần đầu
npm run dev
```

Kiểm tra nhanh:
```powershell
curl.exe -i http://localhost:5000/health              # → 200
curl.exe -s http://localhost:5000/api/v1/collections  # → mảng JSON
curl.exe -i http://localhost:3000                     # → 200
```

---

## Tài khoản dev đã được seed sẵn

`DatabaseSeeder.cs` dòng 41–42 tạo sẵn:

```
email:    dev@vitale.vn
password: DevPass123!
```

Rất nhiều bước verify trong plan (TASK-06, 07, 14) dùng đúng tài khoản này. Sau khi seed xong, xác nhận:

```powershell
curl.exe -s -o NUL -w "%{http_code}`n" -X POST http://localhost:5000/api/v1/auth/login `
  -H "Content-Type: application/json" `
  -d '{\"email\":\"dev@vitale.vn\",\"password\":\"DevPass123!\"}'
# → 200
```

> ⚠️ **TASK-21 đổi chính sách mật khẩu** (tối thiểu 10 ký tự, phải có chữ hoa + ký tự đặc biệt). `DevPass123!` vẫn thoả, nên tài khoản seed không bị ảnh hưởng. Nhưng nếu bạn đổi `DevPassword` trong seeder, nhớ đổi theo ở mọi bước verify.

---

## Ghi mốc trước khi bắt đầu (luật R6)

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx  > ..\docs\fix-plan\_baseline-build.txt 2>&1
dotnet test  backend.slnx  > ..\docs\fix-plan\_baseline-test.txt  2>&1
cd ..\frontend
npx tsc --noEmit           > ..\docs\fix-plan\_baseline-tsc.txt   2>&1
npm test                   > ..\docs\fix-plan\_baseline-jest.txt  2>&1
```

Điền các con số vào phần "Mốc hiện trạng" của `PROGRESS.md`.
Dự kiến **ít nhất 2 test FAIL** (xem `01-BASELINE.md` mục B6) — đó là bình thường, TASK-03 sẽ sửa.

---

## Script hỗ trợ (đã thêm vào `scripts/`)

| Lệnh | Dùng khi nào |
|---|---|
| `.\scripts\check-env.ps1` | Trước khi bắt đầu, và mỗi khi đổi `.env` |
| `.\scripts\dev-up.ps1` | Dựng database (thêm `-All` để chạy cả api + web bằng docker) |
| `.\scripts\dev-up.ps1 -Down` | Dừng mọi thứ |
| `.\scripts\dev-up.ps1 -Reset` | Xoá sạch volume DB rồi dựng lại (hỏi xác nhận) |
| `.\scripts\verify.ps1 -Baseline` | **Một lần duy nhất** trước TASK đầu tiên — ghi mốc |
| `.\scripts\verify.ps1` | Sau **mỗi** TASK — báo đỏ nếu số lỗi/test fail tăng lên |
| `.\scripts\migrate.ps1` | Áp dụng EF migration (script này được tạo ở TASK-09) |

`verify.ps1` ghi log ra `docs/fix-plan/_verify-*.txt` và mốc ra `docs/fix-plan/_baseline.json`.

## Để agent tự chạy theo TASK

Đã thêm `AGENTS.md` và `CLAUDE.md` ở thư mục gốc. Phần lớn công cụ coding AI tự đọc hai file này khi mở repo, nên agent sẽ biết:

- phải đi theo TASK trong `docs/fix-plan/`,
- không sửa file ngoài phạm vi TASK,
- dừng lại và hỏi khi code thật khác đoạn `BEFORE`,
- chạy `verify.ps1` trước khi commit,
- các phiên bản bị ghim (`FluentAssertions` 7.0.0, `dotnet-ef` 9.0.6).

Câu lệnh gợi ý khi giao việc cho MiniMax:

```
Đọc AGENTS.md và docs/fix-plan/00-EXECUTION-RULES.md.
Sau đó thực hiện docs/fix-plan/TASK-02-unify-exceptions.md.
Chỉ làm đúng TASK đó. Chạy hết mục "6. Kiểm chứng" và .\scripts\verify.ps1.
Nếu code thật khác đoạn BEFORE, dừng lại và báo tôi, đừng tự suy diễn.
```

Giao **từng TASK một**, không giao cả cụm — đó là cách giữ cho phạm vi thay đổi đủ nhỏ để kiểm chứng được.
