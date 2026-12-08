# LESSONS — lỗi agent đã mắc, KHÔNG được lặp lại

> Đọc file này **trước mỗi task** (mọi plan, mọi agent: Claude Code, Claude Cowork, MiniMax…).
> Mỗi khi phát hiện **chính mình** làm sai (lệnh sai, đoán sai hiện trạng, phá file, quên bước…), sửa xong thì **thêm 1 mục** theo mẫu dưới, cùng commit với task đang làm.
> Lỗi trùng mục đã có ⇒ không thêm mục mới, tăng "Số lần" + ghi ngày, và làm cho cách phòng tránh chặt hơn.

## Mẫu
```markdown
### L-NNN — <tóm tắt 1 dòng>
- **Ngày / task**: 2026-10-07 / TASK-V3-xx (hoặc "ad-hoc")
- **Số lần**: 1
- **Chuyện gì xảy ra**: <triệu chứng>
- **Nguyên nhân gốc**: <vì sao>
- **Cách phòng tránh (BẮT BUỘC làm)**: <lệnh/quy tắc cụ thể>
```

## Danh sách

### L-001 — Kẹt `.git/index.lock`
- **Ngày / task**: 2026-10-07 / ad-hoc (Claude Cowork) — chủ dự án báo đã xảy ra nhiều lần trước đó
- **Số lần**: nhiều
- **Chuyện gì xảy ra**: git báo `Unable to create '.git/index.lock': File exists`, mọi lệnh git sau đó lỗi.
- **Nguyên nhân gốc**: một tiến trình git bị ngắt giữa chừng (timeout, bị huỷ, chạy song song với VS Code/agent khác) hoặc môi trường không có quyền xoá file để lại file khoá rỗng. Ngay cả `git status` cũng có thể tạo khoá (nó làm mới index).
- **Cách phòng tránh (BẮT BUỘC làm)**:
  1. Lệnh chỉ đọc luôn dùng `git --no-optional-locks status|diff|log` (không tạo khoá).
  2. Không chạy 2 lệnh git cùng lúc; không huỷ lệnh git đang chạy.
  3. Trước `git add/commit/pull`: nếu có `.git/index.lock` ⇒ kiểm không còn git nào chạy (Windows: `tasklist | findstr /i git.exe`; Git Bash: `ps -W | grep -i git`). Không còn ⇒ xoá file khoá rồi chạy tiếp. Còn ⇒ chờ, không xoá.
  4. Môi trường không xoá được file (shell Cowork chưa được cấp quyền xoá): **không chạy lệnh git ghi index** ở đó.

### L-002 — Shell Cowork thấy ~700 file "modified" dù repo sạch
- **Ngày / task**: 2026-10-07 / ad-hoc (Claude Cowork)
- **Số lần**: 1
- **Chuyện gì xảy ra**: `git status` trong shell Linux của Cowork liệt kê hầu hết file là `M`.
- **Nguyên nhân gốc**: file trên Windows dùng CRLF, Windows bật `core.autocrlf=true`, còn git trong shell Linux không có cấu hình đó ⇒ chỉ khác xuống dòng.
- **Cách phòng tránh (BẮT BUỘC làm)**: trong shell Cowork luôn dùng `git -c core.autocrlf=true --no-optional-locks status`. Đừng kết luận "working tree bẩn" khi chưa kiểm `git diff --ignore-cr-at-eol --stat`.

### L-003 — Ghi lại file làm đổi kiểu xuống dòng
- **Ngày / task**: 2026-10-07 / ad-hoc (Claude Cowork sửa `AGENTS.md`)
- **Số lần**: 2 (lần 2: 2026-10-14, ad-hoc sửa chatbot — xem L-013)
- **Chuyện gì xảy ra**: sửa file bằng script Python ở chế độ text ⇒ file CRLF thành LF.
- **Nguyên nhân gốc**: `open(..., 'w')` mặc định đổi xuống dòng.
- **Cách phòng tránh (BẮT BUỘC làm)**: sửa file có sẵn bằng công cụ Edit, hoặc Python `open(p, newline='')` đọc–ghi giữ nguyên `\r\n`. File `.ps1` vẫn phải ASCII (xem `AGENTS.md`).

### L-004 — Viết kế hoạch khi chưa đọc repo
- **Ngày / task**: 2026-10-06 / lập plan v3 lần đầu (Claude Cowork)
- **Số lần**: 1
- **Chuyện gì xảy ra**: plan đoán stack là Vite + React Router, đề xuất làm lại design system / thuật toán GPS / bản đồ 34 tỉnh — những thứ `docs/v2` đã làm xong; phải viết lại toàn bộ.
- **Nguyên nhân gốc**: không mở repo, không đọc `docs/<plan trước>/PROGRESS.md` trước khi lập plan.
- **Cách phòng tránh (BẮT BUỘC làm)**: trước khi lập plan hoặc làm task: đọc `AGENTS.md`, plan gần nhất + `PROGRESS.md`, `package.json`/`*.csproj`, và `grep` file thật cho mọi đường dẫn sẽ ghi vào plan.

### L-005 — Kết luận "không ghi được file" vì `ls` không hiện file bắt đầu bằng dấu chấm
- **Ngày / task**: 2026-10-07 / ad-hoc (Claude Cowork)
- **Số lần**: 1
- **Chuyện gì xảy ra**: thử `touch .claude/commands/.probe` rồi `ls` không thấy ⇒ tưởng thư mục bị khoá, suýt bắt chủ dự án tự chép file; thực ra file đã tạo, còn sót lại trong repo.
- **Nguyên nhân gốc**: `ls` mặc định ẩn dotfile; kiểm thử bằng file tạm rồi không dọn.
- **Cách phòng tránh (BẮT BUỘC làm)**: kiểm sự tồn tại bằng `test -e <file> && echo yes`, hoặc `ls -a`; file thử nghiệm đặt tên không chấm và xoá ngay sau khi kiểm.

### L-006 — Viết file bằng heredoc trong công cụ Bash làm mất dấu `\`
- **Ngày / task**: 2026-10-07 / TASK-V3-06 (Claude Code)
- **Số lần**: 2 (lần 2: 2026-10-07 / V3-06 — sửa regex trong e2e bằng `sed -e "s#\\\\/en…#"` cũng bị gộp ⇒ regex `//en/login/` hỏng)
- **Chuyện gì xảy ra**: tạo `routes.ts` bằng `cat > file <<'EOF'` — chuỗi JS `'/\\'` (hai dấu gạch chéo ngược) bị ghi thành một dấu ⇒ lỗi cú pháp "Unterminated string constant". Ghi chính bài học này bằng heredoc/python cũng bị gộp y như vậy.
- **Nguyên nhân gốc**: lệnh đi qua lớp chuyển chuỗi của công cụ trước khi tới bash; hai gạch chéo ngược liền nhau bị gộp thành một dù heredoc có nháy đơn.
- **Cách phòng tránh (BẮT BUỘC làm)**: nội dung có dấu gạch chéo ngược (regex, chuỗi escape, đường dẫn Windows) ⇒ tạo/sửa bằng công cụ **Write/Edit**, không dùng heredoc, `sed` hay script python viết trong lệnh Bash.

### L-007 — Dùng Write ghi đè một file đã tồn tại
- **Ngày / task**: 2026-10-07 / TASK-V3-10 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: định tạo lớp `AppErrors` nhưng ghi vào đường dẫn `Domain/Exceptions/AppException.cs` ⇒ mất lớp `AppException`, cả solution lỗi build.
- **Nguyên nhân gốc**: không kiểm file đích có tồn tại trước khi dùng Write.
- **Cách phòng tránh (BẮT BUỘC làm)**: trước khi Write file mới, `test -e <file> && echo EXISTS`; file đã có ⇒ dùng Edit. Thêm lớp mới ⇒ file mới riêng.

### L-008 — Sửa migration bằng script Python làm rỗng file
- **Ngày / task**: 2026-10-07 / TASK-V3-10 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: `open()` không truyền `encoding` ⇒ đọc theo cp1252 lỗi, lần sửa sau replace sai chỗ ⇒ file migration rỗng; xoá file `.cs` nhưng để sót `.Designer.cs` ⇒ `dotnet ef` báo "Build failed" (CS0115).
- **Nguyên nhân gốc**: Python trên Windows mặc định cp1252; không kiểm kết quả trước khi chạy bước tiếp.
- **Cách phòng tránh (BẮT BUỘC làm)**: sửa migration bằng công cụ Edit; nếu buộc dùng Python thì `open(p, encoding='utf-8', newline='')` và `assert old in s` trước khi replace. Bỏ migration hỏng ⇒ xoá CẢ `.cs` + `.Designer.cs` và `git checkout` lại `ApplicationDbContextModelSnapshot.cs`.

### L-009 — Truy vấn EF trên thuộc tính tính toán
- **Ngày / task**: 2026-10-07 / TASK-V3-08.1 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: `AnyAsync(a => ... && !a.IsDeleted)` ⇒ 500 ở mọi request chat (EF không dịch được `IsDeleted => DeletedAt.HasValue`); test tích hợp bắt được.
- **Nguyên nhân gốc**: dùng property chỉ-đọc của entity trong LINQ mà không kiểm nó có được map cột không.
- **Cách phòng tránh (BẮT BUỘC làm)**: trong LINQ tới DB chỉ dùng property có cột (`DeletedAt == null`); viết xong truy vấn mới phải chạy ít nhất 1 integration test đi qua nó trước khi làm tiếp.

### L-010 — Heredoc dài trong Bash tool vỡ cú pháp
- **Ngày / task**: 2026-10-07 / TASK-V3-08.1 (Claude Code)
- **Số lần**: 3 (lần 3: TASK-V3-18 — escape xuống dòng (backslash-r backslash-n) trong chuỗi Python sửa qua heredoc biến thành ký tự xuống dòng thật ⇒ SyntaxError)
- **Chuyện gì xảy ra**: heredoc `<<'EOF'` chứa code C#/markdown dài báo `unexpected EOF while looking for matching '` dù đã quote delimiter.
- **Cách phòng tránh (BẮT BUỘC làm)**: nội dung dài (> ~30 dòng) hoặc có backtick/nháy ⇒ ghi bằng Write vào scratchpad / file đích rồi chạy, không nhét vào heredoc. File nguồn CRLF: trong script dùng `chr(13) + chr(10)`, không viết escape xuống dòng qua shell.

### L-011 — Sửa code task kế trong lúc verify task trước đang chạy
- **Ngày / task**: 2026-10-09 / TASK-V3-21 → V3-22 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: chạy `verify.ps1` nền cho V3-21 rồi sửa luôn file backend của V3-22 ⇒ `dotnet build` song song báo file DLL bị testhost khoá; nếu verify chưa qua bước build thì kết quả verify sẽ là code lẫn 2 task.
- **Cách phòng tránh (BẮT BUỘC làm)**: khi verify đang chạy chỉ được ĐỌC (task file, code). Sửa file / build chỉ sau khi verify xong và đã commit task đang làm.

### L-012 — `MSYS_NO_PATHCONV=1` làm hỏng đường dẫn `/c/...` của lệnh docker khác
- **Ngày / task**: 2026-10-09 / TASK-V3-22 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: đặt `export MSYS_NO_PATHCONV=1` để `-v ...:/scripts` của k6 không bị Git Bash đổi; cùng shell đó `docker run --env-file /c/Users/...` không còn được đổi sang `C:\...` ⇒ container API không chạy, cả lượt k6 sau báo lỗi 100 %.
- **Cách phòng tránh (BẮT BUỘC làm)**: khi đã bật `MSYS_NO_PATHCONV=1`, mọi đường dẫn file truyền cho chương trình Windows phải đổi bằng `cygpath -w` (hoặc `pwd -W`). Sau khi khởi động lại container luôn `curl /health` trước khi chạy tải.

### L-013 — Commit làm đổi kiểu xuống dòng cả file (diff 1.300 dòng cho 20 dòng sửa)
- **Ngày / task**: 2026-10-14 / ad-hoc sửa chatbot (Claude Cowork) — lặp lại họ lỗi L-002/L-003
- **Số lần**: 1
- **Chuyện gì xảy ra**: sửa file trong container (đổi CRLF thành LF để sửa, rồi đổi ngược bằng sed thêm ký tự CR vào cuối MỌI dòng) ⇒ dòng cuối không có xuống dòng bị thêm 1 ký tự CR lẻ. Git thấy file "lẫn kiểu xuống dòng" nên `autocrlf` không chuyển, lưu nguyên CRLF vào commit ⇒ `ChatContext.tsx` hiện 1.330 dòng thay đổi. Phải amend lại.
- **Nguyên nhân gốc**: (1) không đọc HẾT `docs/LESSONS.md` trước khi làm (chỉ đọc đoạn cuối, bỏ qua L-001..L-003); (2) chuyển xuống dòng bằng lệnh thô thay vì giữ nguyên byte gốc; (3) commit mà không xem `--stat` trước.
- **Cách phòng tránh (BẮT BUỘC làm)**:
  1. Đầu mỗi task: đọc TOÀN BỘ `docs/LESSONS.md` (không `tail`).
  2. Sửa file CRLF: sửa trực tiếp trên máy bằng Python đọc–ghi dạng bytes (`open(p,'rb')` / `open(p,'wb')`), thay đúng đoạn cần sửa, dùng xuống dòng của chính file đó. Không đổi cả file sang LF rồi đổi ngược.
  3. Sau khi sửa, so số ký tự CR với số dòng (`grep -c` CR vs `wc -l`) và đuôi file (`tail -c 4 | od -c`) phải giống bản gốc.
  4. TRƯỚC `git commit`: chạy `git -c core.autocrlf=true diff --cached --stat`. Số dòng đổi phải khớp với phần mình sửa; file nào đổi hàng trăm dòng bất thường ⇒ dừng, sửa, không commit.

### L-014 — Script Python sửa file bằng bytes chứa chữ tiếng Việt
- **Ngày / task**: 2026-10-15 / TASK-V4-02 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: viết `b'... ngoài ...'` trong script Python qua heredoc ⇒ `SyntaxError: bytes can only contain ASCII literal characters`; may là script dừng trước khi ghi nên file không hỏng.
- **Nguyên nhân gốc**: literal `b'...'` chỉ nhận ASCII; ký tự UTF-8 qua lớp chuyển chuỗi của shell còn bị đổi thành ký tự lạ.
- **Cách phòng tránh (BẮT BUỘC làm)**: thêm/sửa dòng có tiếng Việt ⇒ dùng công cụ Edit. Script chỉ để xoá/di chuyển khối (không chứa chữ tiếng Việt mới); cần chèn chữ thì đọc `.decode('utf-8')`, sửa trên `str`, ghi `.encode('utf-8')`, và script ghi bằng Write vào scratchpad (L-010).

### L-015 — Viết SQL thô theo tên cột trong plan, không đối chiếu DB
- **Ngày / task**: 2026-10-15 / TASK-V4-06 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: câu `DELETE FROM travelers … WHERE t.is_anonymous` lỗi `42703: column t.is_anonymous does not exist` — cột thật là `"IsAnonymous"`. Kết quả `information_schema` đã truy vấn ngay trước đó không có `is_anonymous` mà không để ý; test tích hợp bắt được.
- **Nguyên nhân gốc**: tin tên cột trong plan; không phải bảng nào cũng có `HasColumnName` snake_case.
- **Cách phòng tránh (BẮT BUỘC làm)**: trước khi viết SQL thô (`ExecuteSqlRaw/Interpolated`, script `.sql`), liệt kê cột thật: `docker exec vitale_db psql -U postgres -d vitale_db -tAc "select column_name from information_schema.columns where table_name='<bảng>'"` và so từng tên cột dùng trong câu SQL; rồi chạy ít nhất 1 integration test đi qua câu đó (L-009).

### L-016 — Edit khớp PHẦN ĐẦU một dòng ⇒ chèn nội dung mới vào giữa dòng
- **Ngày / task**: 2026-10-15 / TASK-V4-06 (Claude Code)
- **Số lần**: 2 (lần 2: 2026-12-08, `sed '107s/^/<chú thích>/'` dán chú thích vào đầu dòng `it(` ⇒ cả test thành chú thích; chèn dòng mới phải dùng `sed '107i ...'` hoặc thêm `
`, rồi xem lại `sed -n` trước khi chạy test)
- **Chuyện gì xảy ra**: thêm L-015 bằng Edit với `old_string` là nửa đầu dòng cuối của L-014 ⇒ nửa sau dòng đó bị đẩy xuống cuối L-015; `diff --stat` hiện `8 +, 1 -` (thêm mục mới mà lại có dòng bị xoá) mới phát hiện, sau khi đã commit.
- **Nguyên nhân gốc**: chỉ chép đoạn đầu dòng làm `old_string` cho ngắn.
- **Cách phòng tránh (BẮT BUỘC làm)**: thêm khối mới sau một dòng ⇒ `old_string` phải là TRỌN dòng đó (hoặc neo vào dòng tiêu đề kế tiếp). Trước commit, đọc `--stat`: chỉ thêm nội dung mà có dòng `-` ⇒ xem `git diff` dòng đó trước khi commit.

### L-017 — Dừng `next dev` chạy nền bằng TaskStop ⇒ tiến trình node vẫn sống, `next dev` sau báo "Another next dev server is already running"
- **Ngày / task**: 2026-10-15 / TASK-V4-19 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: chạy `npx next dev -p 3100` nền để quay video, dừng bằng TaskStop; Playwright sau đó không dựng được web server (`Exit code: 1`) vì node của dev server cũ vẫn nghe cổng 3100 và giữ khoá `.next/dev`.
- **Nguyên nhân gốc**: trên Windows, dừng shell cha không giết tiến trình con `node`.
- **Cách phòng tránh (BẮT BUỘC làm)**: sau khi dừng dev server tự chạy, kiểm `netstat -ano | grep -E ":<cổng> " | grep LISTEN`; còn ⇒ `taskkill //PID <pid> //F` (chỉ PID mình đã khởi động). Ưu tiên để Playwright tự dựng `webServer` thay vì tự chạy `next dev`.

### L-018 — Script ghi PROGRESS lỗi nhưng lệnh commit vẫn chạy ⇒ commit thiếu PROGRESS
- **Ngày / task**: 2026-10-15 / TASK-V4-19 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: một lệnh Bash gồm `python - <<'EOF' … EOF` (ghi PROGRESS) rồi dòng `git add … && git commit …`. Python lỗi cú pháp (`\U` của đường dẫn Windows trong chuỗi thường) nhưng dòng git là lệnh riêng nên vẫn chạy ⇒ commit `4568e9e` không có PROGRESS; phải thêm commit docs. Lần sửa đầu lại hỏng vì truyền chữ tiếng Việt qua tham số dòng lệnh (Windows đổi mã).
- **Nguyên nhân gốc**: không nối bước ghi tài liệu với bước commit bằng `&&`; không đọc `--stat` trước khi commit.
- **Cách phòng tránh (BẮT BUỘC làm)**: tách 2 lệnh: (1) ghi PROGRESS — nội dung viết bằng Write ra file tạm (cả dòng bảng, dạng JSON), script chỉ đọc file rồi chèn, không đưa chữ Unicode / đường dẫn Windows vào chuỗi Python hay argv; (2) commit ở lệnh sau, chỉ khi (1) in `ok` và `git diff --cached --stat` có `docs/v4/PROGRESS.md`.

### L-019 — Xoá trang Next.js ⇒ file sinh tự động `.next/**/types/validator.ts` cũ làm `tsc` / `next build` lỗi giả
- **Ngày / task**: 2026-10-15 / TASK-V4-24 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: xoá `app/auth/facebook/callback/page.tsx` ⇒ `verify.ps1` báo `tsc: 2 error` (TS2307 "Cannot find module …/auth/facebook/callback/page.js") và `npm run build` "Failed to type check". Lỗi nằm trong `.next/types/validator.ts` và `.next/dev/types/validator.ts` — Next sinh ra, `tsconfig` có include; `next build` chỉ sinh lại `.next/types`, còn `.next/dev/types` chỉ được `next dev` sinh lại.
- **Nguyên nhân gốc**: thư mục `.next` của máy dev giữ danh sách trang cũ; máy sạch (clone mới) không bị.
- **Cách phòng tránh (BẮT BUỘC làm)**: task có xoá / đổi tên trang trong `src/app` ⇒ trước khi chạy verify xoá `frontend/.next/types` và `frontend/.next/dev/types` (file sinh, an toàn), rồi chạy `npm run build`. Không sửa tay file trong `.next`.

### L-020 — Chạy `verify.ps1` khi Docker Desktop chưa chạy ⇒ 327 test backend "fail" giả
- **Ngày / task**: 2026-10-16 / sửa FINDINGS sau V4-28 (Claude Code)
- **Số lần**: 4 (lần 4: 2026-11-01, member chat = Premium — không đọc LESSONS trước khi verify; lần 3: 2026-10-21, sửa nút tải ảnh admin — Docker tắt giữa phiên (máy ngủ/khởi động lại), không kiểm lại trước verify; lần 2: 2026-10-20, thêm nội dung điểm đến — phiên dài chỉ sửa JSON, quên kiểm Docker trước verify, 332 fail giả)
- **Chuyện gì xảy ra**: máy khởi động lại qua đêm, Docker Desktop chưa mở; `verify.ps1` báo `test: 372 passed, 327 failed` + "HOI QUY" — mọi test tích hợp (Testcontainers) không dựng được Postgres. Mất 1 lượt verify (~10 phút).
- **Nguyên nhân gốc**: không kiểm Docker trước khi chạy verify; coi môi trường như hôm trước.
- **Cách phòng tránh (BẮT BUỘC làm)**: đầu phiên và trước verify: `docker info --format '{{.ServerVersion}}'` phải in phiên bản. Lỗi `dockerDesktopLinuxEngine` ⇒ mở `C:\Program Files\Docker\Docker\Docker Desktop.exe`, chờ `docker info` chạy được rồi mới verify. Verify báo hàng trăm test backend fail cùng lúc ⇒ kiểm Docker trước khi đọc code.

### L-021 — Chạy Playwright song song trên `next dev` dù FINDINGS V4-010 đã ghi ⇒ fail giả, phải chạy lại
- **Ngày / task**: 2026-10-15 / TASK-V4-28 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: `npx playwright test --project=chromium --workers=2` ⇒ 9 fail; chạy lại tuần tự 2 test hết fail (V4-010: `next dev` nguội trả 500 / chậm khi nhiều worker cùng mở trang). Mất ~6 phút.
- **Nguyên nhân gốc**: không đọc lại FINDINGS đang mở về chính công cụ mình sắp chạy.
- **Cách phòng tránh (BẮT BUỘC làm)**: từ 16/10 `playwright.config.ts` tự dùng 1 worker khi tự dựng dev server và `e2e/global-setup.ts` mở trước các trang chính — **không** truyền `--workers` > 1 trừ khi có `PLAYWRIGHT_BASE_URL` trỏ server đã build. Kết quả e2e lạ ⇒ đọc FINDINGS liên quan trước khi kết luận lỗi code.

### L-022 — Lệnh Bash đọc stdin (`cat > /dev/null`) treo tới hết 120 s timeout
- **Ngày / task**: 2026-10-21 / ad-hoc sửa màn hết lượt (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: mở đầu lệnh bằng `cat > /dev/null;` trước `python - <<'EOF'` ⇒ `cat` chờ stdin mãi, lệnh bị đẩy ra nền sau 120 s, script không chạy (may là chưa ghi file). Cùng phiên: script chụp ảnh tạm dùng `getByRole('dialog')` không có `name` ⇒ bắt nhầm ngăn kéo lịch sử (cũng là dialog) nên chụp khi màn khoá chưa hiện.
- **Nguyên nhân gốc**: gõ lệnh thừa không có đầu vào; locator quá rộng.
- **Cách phòng tránh (BẮT BUỘC làm)**: không gọi `cat`/`read`/lệnh đọc stdin mà không có file hoặc heredoc đi kèm. Sửa chuỗi trong file ⇒ dùng Edit (L-006/L-014). Locator Playwright cho dialog luôn kèm `{ name: <tiêu đề> }`.

### L-023 — Để dữ liệu làm việc trong thư mục scratchpad/temp ⇒ bị dọn, mất kết quả nhiều giờ
- **Ngày / task**: 2026-10-25 / ad-hoc dữ liệu quán ăn (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: giờ mở cửa 89 quán (`hours_done.json`), toạ độ, 11 quán mới đã soát nằm trong `%TEMP%/claude/.../scratchpad/` — sau vài ngày các file rời bị dọn, phải lấy lại từ đầu.
- **Nguyên nhân gốc**: scratchpad là thư mục tạm của phiên, không bền.
- **Cách phòng tránh (BẮT BUỘC làm)**: dữ liệu cần giữ quá 1 phiên (kết quả agent, data thô cho migration) để trong repo ở thư mục đã gitignore: `mm-out/`. Scratchpad chỉ cho file dùng-một-lần.

### L-024 — Cho MiniMax executor ghi kết quả vào `.claude/` ⇒ Write/Edit bị chặn, chạy hết lượt mà không ghi được gì
- **Ngày / task**: 2026-10-25 / ad-hoc dữ liệu quán ăn (Claude Code + MiniMax)
- **Số lần**: 1
- **Chuyện gì xảy ra**: 4/5 lô MiniMax hết 150 lượt, 0 quán ghi ra file; lô còn lại phải lách bằng curl/`bash -c`. Log còn cho thấy executor thử `bash -c`, `node -e`, tự viết ~40 script Python dù allowlist chỉ có `curl` + 1 script.
- **Nguyên nhân gốc**: Claude Code chặn ghi vào thư mục `.claude/` (thư mục cấu hình); spec lại bảo ghi `.claude/mm-out/`.
- **Cách phòng tránh (BẮT BUỘC làm)**: spec MiniMax ghi kết quả vào `mm-out/` ở gốc repo; spec bắt ghi file SAU MỖI mục (không dồn cuối); chạy thử 1 lô ngắn (`--max-turns 20`) kiểm file có được ghi trước khi chạy song song nhiều lô. Đừng coi allowlist `--allow` là ranh giới bảo mật chắc chắn.

### L-025 — Sinh migration dữ liệu rồi sửa lại ⇒ DB dev giữ bản đầu (container `dotnet watch` đã tự áp)
- **Ngày / task**: 2026-10-30 / ad-hoc danh bạ quán OSM (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: sinh `OsmFoodPlaces` (1.236 quán), sửa script (NFC, lọc tên rác) rồi sinh lại (1.229) — nhưng `vitale_api` chạy `dotnet watch` trên thư mục `backend` mount vào container nên đã build + áp bản đầu ngay khi file xuất hiện; `__EFMigrationsHistory` có tên migration ⇒ bản mới không chạy lại. Phát hiện nhờ đếm row sau khi restart.
- **Nguyên nhân gốc**: coi DB dev chỉ đổi khi mình `docker restart vitale_api`.
- **Cách phòng tránh (BẮT BUỘC làm)**: migration dữ liệu sinh từ script ⇒ sửa xong mới ghi vào `backend/Infrastructure/Migrations/` (ghi nháp ra `mm-out/`), hoặc sau lần sinh cuối kiểm số row trên DB dev; lệch thì xoá dữ liệu của migration đó + dòng `__EFMigrationsHistory` tương ứng rồi restart `vitale_api` (chỉ trên DB dev).

### L-026 — Script soát dùng glob hẹp hơn tên file executor ghi ⇒ 15 quán đã tra không bao giờ được soát
- **Ngày / task**: 2026-10-30 / ad-hoc tra menu quán OSM (Claude Code + MiniMax)
- **Số lần**: 1
- **Chuyện gì xảy ra**: lô 4 được chia lại thành 6 phần ghi `mm-out/menu_4_p1..p6.json`, nhưng `verify_menu.py` chỉ đọc `menu_[0-9].json` ⇒ migration `MenuDishes` chỉ có 8 quán từ 11 kết quả; 15 kết quả của các phần (6 quán đạt) bị bỏ im lặng. Phát hiện ở phiên sau khi đếm ref.
- **Nguyên nhân gốc**: đổi cách chia lô / tên file đầu ra mà không sửa script đọc; script không in danh sách file đã đọc.
- **Cách phòng tránh (BẮT BUỘC làm)**: script gom kết quả đọc theo glob rộng (`menu_*.json` trừ file đầu vào) và in số dòng đã đọc; trước khi sinh migration so tổng số ref trong mọi file đầu ra với con số script báo `tổng`.

### L-027 — Test tích hợp ghi nhiều token vào ngân sách hệ thống ⇒ các test chat sau "fail" 503
- **Ngày / task**: 2026-11-01 / ad-hoc tài khoản đăng nhập chat ngang Premium (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: nâng hạn mức member 3 → 50 ⇒ `LongAnswers_EachCostOneQuestion_ThenLimitReached` ghi 50 × 15.000 token vào hàng tổng `chat_daily_usage` (DB Testcontainers dùng chung cả collection `api`). Nới `CHAT_GLOBAL_DAILY_TOKENS` bằng `WithWebHostBuilder` chỉ cứu test đó; 10 test chat sau nhận `CHAT_BUDGET_EXHAUSTED` 503.
- **Nguyên nhân gốc**: override cấu hình ≠ cô lập dữ liệu; trạng thái toàn hệ thống trong DB chung vẫn còn.
- **Cách phòng tránh (BẮT BUỘC làm)**: test nào đẩy bộ đếm toàn hệ thống (token chat, ký tự TTS…) gần/qua ngưỡng mặc định ⇒ ghi lại giá trị trước test và trả lại trong `finally` (xem `ChatQuotaPerQuestionTests`, `TtsBudgetTests`).

### L-028 — Test xếp hạng pass nhờ tiebreak, không nhờ tính năng đang test
- **Ngày / task**: 2026-11-14 / ad-hoc nạp sự kiện cmap.vn vào KB (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: test "bài event bị giảm điểm khi khách không hỏi sự kiện" pass ngay lần đầu. Thử đặt hệ số giảm điểm về 1 thì test vẫn pass: bài event được seed dưới category ngẫu nhiên `test_…` nên điều kiện `category = 'event'` không bao giờ đúng; thứ tự đúng chỉ nhờ `ts_rank` tiebreak.
- **Nguyên nhân gốc**: helper test cô lập dữ liệu bằng category ngẫu nhiên, trong khi tính năng lại phụ thuộc chính giá trị category.
- **Cách phòng tránh (BẮT BUỘC làm)**: test xếp hạng / lọc mới viết ⇒ tạm tắt đúng nhánh code đang test (vd đổi hệ số về 1) và xác nhận test FAIL, rồi bật lại. Tính năng phụ thuộc category ⇒ seed đúng category thật, cô lập bằng tiền tố topic và dọn theo tiền tố.

### L-029 — Test seed thời gian bằng `DateTime.Parse("...Z")` ⇒ lệch 7 giờ, test ranh giới ngày VN pass giả
- **Ngày / task**: 2026-11-15 / Traffic dashboard Task 6 (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: `TrafficReportTests.VnDayBoundary` seed `2025-04-01T17:30Z` qua `DateTime.SpecifyKind(DateTime.Parse(iso), Utc)`. Thử đổi bucket sang `AT TIME ZONE 'UTC'` thì test vẫn pass: `Parse` chuỗi có `Z` trả giờ **máy** (UTC+7, Kind Local) ⇒ sự kiện thật ở `00:30Z` ngày 02, giờ UTC hay giờ VN đều rơi vào ngày 02.
- **Nguyên nhân gốc**: `DateTime.Parse` mặc định đổi sang giờ local; `SpecifyKind` chỉ đổi nhãn, không đổi giá trị.
- **Cách phòng tránh (BẮT BUỘC làm)**: parse ISO UTC trong test bằng `DateTime.Parse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal)` (hoặc `new DateTime(..., DateTimeKind.Utc)`); test quy tắc múi giờ ⇒ thử đột biến (đổi múi giờ trong SQL) xem test có đỏ không.

### L-030 — `gcloud --update-env-vars "^@^KEY=..."` qua cmd.exe ⇒ tạo biến sai tên `@KEY`, báo "đã deploy" sai
- **Ngày / task**: 2026-11-30 / ad-hoc đổi `MINIMAX_API_KEY` trên Cloud Run (Claude Code)
- **Số lần**: 1
- **Chuyện gì xảy ra**: gọi `gcloud` từ Python `subprocess(..., shell=True)` trên Windows với `^@^MINIMAX_API_KEY=<key>`. cmd.exe nuốt dấu `^` (ký tự escape) ⇒ Cloud Run có thêm biến `@MINIMAX_API_KEY`, còn `MINIMAX_API_KEY` thật vẫn là key cũ. Lệnh trả 0, `/health` vẫn healthy ⇒ đã báo chủ dự án là xong.
- **Nguyên nhân gốc**: `gcloud` trên Windows là `gcloud.cmd`, luôn chạy qua cmd.exe; chỉ kiểm exit code + health, không đọc lại giá trị biến.
- **Cách phòng tránh (BẮT BUỘC làm)**: trên Windows không dùng cú pháp delimiter `^...^` của gcloud (giá trị không có dấu phẩy thì truyền thẳng `KEY=value`). Sau mọi lần đổi env Cloud Run ⇒ `gcloud run services describe ... --format=json` so giá trị với nguồn (không in ra) và liệt kê tên biến để bắt biến lạ; đổi key AI ⇒ gọi thử 1 câu chat.

### L-031 — Bản build Cloudflare (và `next dev`) dùng `globals.css` CŨ do bộ nhớ đệm đĩa Turbopack ⇒ production mất phần chế độ tối
- **Ngày / task**: 2026-12-08 / ad-hoc chế độ sáng/tối (Claude)
- **Số lần**: 1
- **Chuyện gì xảy ra**: commit `90a4f90` thêm khối `.dark{…}` vào `globals.css`. Production build đúng commit đó (`version.json`), JS mới, nhưng file CSS là bản biên dịch của `globals.css` trước commit (trùng tên `3t2yd8o8js1xd.css`, 164 739 byte) ⇒ header trắng, chữ tối trên nền đêm. `next dev` trên máy Windows cũng phát CSS thiếu y hệt. Build sạch (`rm -rf .next`) thì đúng.
- **Nguyên nhân gốc**: Next 16.3 bật mặc định `turbopackFileSystemCacheForBuild` / `ForDev`; Workers Builds khôi phục `.next/cache` giữa các lần build ⇒ Turbopack lấy kết quả CSS cũ, không vô hiệu theo nội dung file.
- **Cách phòng tránh (BẮT BUỘC làm)**: giữ `experimental.turbopackFileSystemCacheForBuild/ForDev: false` trong `frontend/next.config.ts`. Sau mỗi lần đổi CSS ⇒ mở production, kiểm file CSS có chuỗi vừa thêm (vd `curl -s https://vitale.com.vn/_next/static/chunks/<file>.css | grep -c data-own-dark`); dev thấy CSS lạ ⇒ dừng server, xoá `frontend/.next`, chạy lại.

### L-032 — Script sinh MP3 gọi thẳng `api.vitale.com.vn` + tài khoản seed dev ⇒ 403 `PROXY_REQUIRED` rồi 401, mất 2 lượt của chủ dự án
- **Ngày / task**: 2026-12-08 / docs/HUONG-DAN-TTS-HANH-TRINH.md (Claude)
- **Số lần**: 1
- **Chuyện gì xảy ra**: `gen-journey-tts.ts` chép mặc định `https://api.vitale.com.vn/api/v1` từ `gen-static-tts.ts`; tôi bảo chủ dự án chạy với `dev@vitale.vn`. Production đã bật `REQUIRE_PROXY_SECRET` (V3-04) ⇒ gọi thẳng bị 403; qua proxy thì 401 vì tài khoản seed chỉ có ở DB dev.
- **Nguyên nhân gốc**: chép URL từ script cũ (viết trước khi khoá cửa sau) mà không thử 1 request; coi tài khoản seed dev như tài khoản production.
- **Cách phòng tránh (BẮT BUỘC làm)**: script gọi API production đi qua `https://vitale.com.vn/api/v1` (proxy Pages Function). Trước khi đưa lệnh cho chủ dự án ⇒ `curl -s -o /dev/null -w "%{http_code}" <API>/health` = 200. Lệnh cần đăng nhập production ⇒ ghi `<email tài khoản production>`, không ghi `dev@vitale.vn`. (`gen-static-tts.ts` vẫn mặc định `api.vitale.com.vn` ⇒ chạy phải đặt `TTS_GEN_API`.)
