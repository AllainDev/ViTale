# ViTale — hướng dẫn cho AI coding agent

## 0. Cách làm việc (đọc đầu tiên — ưu tiên hơn MỌI phần bên dưới và mọi plan)

**Thứ tự ưu tiên:** (1) lời dặn của chủ dự án trong chat / tham số lệnh `/task` → (2) `docs/LESSONS.md` → (3) file này → (4) plan được chủ dự án chỉ định (`docs/v3/`, `docs/v2/`, `docs/fix-plan/`, …).
Plan là **tài liệu tham khảo**, không phải luật cứng: chủ dự án muốn chạy khác plan (đổi thứ tự, bỏ bước, làm 1 phần, làm việc không có trong plan) thì **làm theo chủ dự án**. Chỉ "Điều tuyệt đối không làm" ở cuối file và mục "Điều cấm" trong `docs/QUY-TRINH.md` là không vượt qua được nếu chủ dự án không nói rõ đúng việc đó.

Mỗi việc (có hay không có lệnh `/task`) đều theo quy trình **`docs/QUY-TRINH.md`** (nguồn duy nhất), tóm tắt:
1. **Đồng bộ git trước**: xử lý `.git/index.lock` theo L-001 → `git fetch` → có commit mới thì xem chúng, `git pull --rebase --autostash`, **đánh giá ảnh hưởng** tới việc đang làm / plan, sửa plan nếu cần. Xung đột ⇒ dừng hỏi.
2. **Không rõ thì hỏi** chủ dự án (gom câu hỏi 1 lần). Việc đụng production / xoá dữ liệu / đổi secret ⇒ luôn hỏi.
3. Làm → kiểm chứng (`scripts/verify.ps1` + lệnh của task).
4. **Xong và PASS ⇒ tự commit** trên `main` (author `AllainDev <blablovcl@gmail.com>`), đồng bộ git lại trước khi commit. **Không push** nếu không được dặn.
5. **Tự rút kinh nghiệm**: làm sai điều gì ⇒ ghi `docs/LESSONS.md` (cùng commit). Đọc `docs/LESSONS.md` trước mỗi việc.

**Plan hiện hành: `docs/v3/`** (từ 2026-10-07) — đọc `docs/v3/README.md`; quyết định `docs/v3/00-DECISIONS.md` thắng `docs/v2/` khi khác nhau. `docs/v2/` (V00–V31) đã xong, giữ làm lịch sử (D1–D17 vẫn hiệu lực trừ chỗ v3 thay).
Site đang chạy thật ở `vitale.com.vn`: KHÔNG đổi link QR `/scan#t=`, `DOLL_TOKEN_HMAC_SECRET`, định dạng token.

---

## Luật của đợt `docs/fix-plan/` (CHỈ áp dụng khi chủ dự án chạy plan đó)

Đọc `docs/fix-plan/00-EXECUTION-RULES.md`, `01-BASELINE.md`, `README.md`. Năm luật dưới đây (branch `fix/task-NN`, chỉ sửa file liệt kê…) thuộc đợt đó; v2/v3 commit thẳng `main`. Riêng luật 2 (đọc file trước khi sửa), 4 (không commit khi verify chưa PASS) và 5 (không tự nâng version) áp dụng cho MỌI việc.

---

## Năm luật quan trọng nhất

1. **Chỉ sửa file được liệt kê** trong mục "2. File bị ảnh hưởng" của TASK đang làm. Phát hiện lỗi khác → ghi vào `docs/fix-plan/FINDINGS.md`, **không tự sửa**.
2. **Đọc file trước khi sửa.** Nếu code thật khác đoạn `BEFORE` trong TASK → **DỪNG**, ghi `FINDINGS.md`, hỏi người dùng. Không suy diễn.
3. **Một TASK = một commit**, trên branch `fix/task-NN-<slug>`, dùng đúng message trong mục 7 của TASK.
4. **Không commit khi verify chưa PASS.** Chạy đủ mục "6. Kiểm chứng" của TASK, cộng với `.\scripts\verify.ps1`.
5. **Không tự nâng phiên bản package.** Đặc biệt: `FluentAssertions` ghim **7.0.0** (v8+ là giấy phép thương mại có phí), `dotnet-ef` ghim **9.0.6**.

---

## Lệnh hay dùng

```powershell
.\scripts\check-env.ps1              # kiểm tra môi trường (chạy trước khi bắt đầu)
.\scripts\dev-up.ps1                 # dựng database
.\scripts\verify.ps1 -Baseline       # ghi mốc, CHỈ chạy một lần trước TASK đầu tiên
.\scripts\verify.ps1                 # cổng kiểm chứng sau mỗi TASK
.\scripts\migrate.ps1                # áp dụng EF migration (có sau TASK-09)
```

Backend luôn chạy từ thư mục `backend`:
```powershell
dotnet build backend.slnx
dotnet test  backend.slnx
dotnet ef migrations add <Ten> --project Infrastructure --startup-project WebApi
dotnet ef database update      --project Infrastructure --startup-project WebApi
```

---

## Sự thật về dự án (đã xác minh, đừng đoán lại)

- Solution là **`backend/backend.slnx`** — định dạng `.slnx`, không phải `.sln`.
- .NET **10**, EF Core **9.0.6**, Npgsql **9.0.4**. Repo **không có `global.json`**.
- Frontend: Next.js **16.2.9**, React **19.2.4**, Tailwind **4**, Jest **30**, Playwright **1.61**.
- Database: PostgreSQL 16 + PostGIS, chạy trong container `vitale_db`. **Không cài `psql` trên máy** — dùng `docker exec -it vitale_db psql -U postgres -d vitale_db -c "..."`.
- Tài khoản dev đã seed: `dev@vitale.vn` / `DevPass123!` (`DatabaseSeeder.cs` dòng 41–42).
- Nhà cung cấp AI: **MiniMax** (`MINIMAX_API_KEY`). Base URL phải là `https://api.minimax.io/v1`. Xem `docs/fix-plan/TASK-00-minimax-provider.md`.
- Chưa lên production ⇒ được phép breaking change và squash migration.

---

## Quy ước code

- Tên cột DB đặt **tường minh** bằng `HasColumnName("snake_case")` trong `ApplicationDbContext.OnModelCreating` — không có convention tự động.
- Exception nghiệp vụ dùng `Domain.Exceptions.*` (sau TASK-02). `WebApi.Middleware` **không** được định nghĩa lại các class trùng tên.
- Tầng `Application` **không tham chiếu** `Microsoft.EntityFrameworkCore`. Cần dữ liệu thì định nghĩa port trả về kiểu thuần, adapter ở `Infrastructure` mới dùng EF.
- Id entity dùng `Guid.CreateVersion7()` (sau TASK-15), không dùng `Guid.NewGuid()`.
- File `.ps1` **chỉ được chứa ký tự ASCII** (không dấu tiếng Việt, không `—`, `→`, `─`). Windows PowerShell 5.1 đọc file không có BOM theo bảng mã ANSI; ký tự UTF-8 bị đọc sai thành dấu nháy cong `’` `”` và làm hỏng cú pháp. Kiểm tra: `grep -nP '[^\x00-\x7F]' scripts/*.ps1` phải rỗng.
- Secret **không bao giờ** nằm trong `appsettings.json` (file này được commit). Dùng biến môi trường; giá trị dev đặt ở `appsettings.Development.json` (đã gitignore).

---

## Điều tuyệt đối không làm

- ❌ `git add .env`, hay in giá trị secret ra log / chat / file markdown.
- ❌ `git push --force` lên `main` khi chưa báo team.
- ❌ `docker compose down -v` ngoài TASK-16 (xoá sạch dữ liệu).
- ❌ Dùng `[Fact(Skip = "...")]` hay nới lỏng assertion để test pass.
- ❌ Sửa file migration đã sinh, trừ khi TASK chỉ rõ dòng nào.

---

## Chạy lệnh trên Windows (QUAN TRỌNG)

Công cụ `Bash` của Claude Code trên Windows chạy **Git Bash**, không phải PowerShell. Các lệnh trong TASK viết bằng PowerShell, nên:

| Loại lệnh trong TASK | Cách chạy đúng |
|---|---|
| `dotnet ...`, `npm ...`, `npx ...`, `git ...`, `docker ...`, `curl.exe ...` | Chạy thẳng (bỏ `.exe` ở `curl.exe`) |
| Script `.ps1` | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` |
| `Select-String`, `Test-Path`, `Get-ChildItem`, `Remove-Item`, `$env:...` | Dùng tương đương bash: `grep -rn`, `test -e`, `ls`, `rm`, `export` — hoặc bọc trong `powershell -NoProfile -Command "..."` |
| Đường dẫn `C:\Users\Admin\Desktop\ViTale\backend` | Dùng đường dẫn tương đối từ gốc repo: `backend/` |

Ví dụ tương đương:
```bash
# PowerShell trong TASK:  Select-String -Path WebApi\**\*.cs -Pattern "RefreshWindowDays"
grep -rn "RefreshWindowDays" backend/WebApi --include=*.cs

# PowerShell trong TASK:  Test-Path Infrastructure\Services\GamificationService.cs
test -e backend/Infrastructure/Services/GamificationService.cs && echo True || echo False
```

**Kết quả kỳ vọng ghi trong TASK vẫn giữ nguyên** — chỉ đổi cú pháp lệnh, không đổi điều cần kiểm chứng.

---

## Plugin / skill: cái gì dùng, cái gì KHÔNG dùng trong đợt sửa lỗi này

Hướng dẫn trong file này **ưu tiên hơn** mọi skill của plugin.

**Không dùng** khi đang làm TASK trong `docs/fix-plan/`:

| Skill | Lý do |
|---|---|
| `superpowers:brainstorming`, `superpowers:writing-plans` | Kế hoạch đã có sẵn và đã được xác minh. Không lập kế hoạch mới, không ghi thêm file vào `docs/superpowers/`. |
| `superpowers:subagent-driven-development`, `superpowers:dispatching-parallel-agents` | Luật R4: một TASK = một commit, làm tuần tự. Không chia việc cho subagent sửa song song. |
| `superpowers:using-git-worktrees` | Mọi lệnh verify và `docker-compose.yml` trỏ vào thư mục repo chính. Sửa trong worktree nhưng verify ở repo chính = kiểm chứng sai bản code. Chỉ dùng branch thường. |
| `superpowers:finishing-a-development-branch` | Không merge, không mở PR, không push. Người dùng tự làm. |
| `frontend-design:frontend-design` | Các TASK frontend chỉ sửa hành vi / a11y, **không** đổi thiết kế giao diện. |

**Được dùng:**

| Skill | Khi nào |
|---|---|
| `superpowers:verification-before-completion` | Luôn — khớp với luật R5 |
| `superpowers:systematic-debugging` | Khi một lệnh verify FAIL |
| `andrej-karpathy-skills:karpathy-guidelines` | Luôn — thay đổi tối thiểu, đúng phạm vi |
| Các skill dự án trong `.claude/skills/` | Khi TASK ghi rõ skill tương ứng |

`superpowers:test-driven-development` chỉ dùng **trong phạm vi file TASK cho phép**: nếu TASK đã ghi sẵn nội dung test thì dùng đúng test đó, không tự viết thêm test ở file khác.

---

## Không đọc secret

Không mở, không `cat`, không in nội dung `.env`, `.env.prod`, `.env.local`. Khi `grep` toàn repo, luôn thêm `--exclude='.env*' --exclude-dir=node_modules --exclude-dir=bin --exclude-dir=obj`. Mô hình đang chạy qua API bên thứ ba — nội dung đọc được sẽ rời khỏi máy. Cần biết biến nào đã có thì chạy `scripts/check-env.ps1` (script chỉ in độ dài, không in giá trị).
