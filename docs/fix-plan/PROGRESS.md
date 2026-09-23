# PROGRESS — Nhật ký thực thi

> Ghi vào file này **sau mỗi TASK**, theo đúng mẫu. Đây là bằng chứng cho `R10` trong `00-EXECUTION-RULES.md`.

---

## Mốc hiện trạng (chạy MỘT LẦN trước TASK-01)

```
Ngày chạy: ____________

dotnet build backend.slnx   → ___ error, ___ warning
dotnet test  backend.slnx   → ___ passed, ___ failed, ___ skipped
npx tsc --noEmit            → ___ error
npm test (frontend)         → ___ passed, ___ failed
npm run build (frontend)    → PASS / FAIL
```

Danh sách test đang FAIL ở mốc (dự kiến ít nhất 2 — xem `01-BASELINE.md` mục B6):

```
1. ChatProviderChainTests.CompleteAsync_ThrowsAggregate_WhenAllProvidersFail
2. ChatProviderChainTests.CompleteAsync_DoesNotFallback_OnNonRetryableError
3. (điền thêm nếu có)
```

---

## Mẫu ghi cho mỗi TASK

```markdown
## TASK-NN — <tên> — ✅ / ❌ / ⏸️

- **Ngày**: ____________
- **Người/agent làm**: ____________
- **Branch**: fix/task-NN-<slug>
- **Commit**: <sha đầy đủ>

### File đã sửa
- path/to/file.cs (sửa)
- path/to/new.cs (tạo mới)
- path/to/old.cs (xoá)

### Verify
| Lệnh | Kết quả |
|---|---|
| `dotnet build backend.slnx` | PASS — 0 error, N warning |
| `dotnet test backend.slnx` | PASS — X passed, 0 failed |
| (lệnh riêng của TASK) | PASS / FAIL + output |

### Lệch so với TASK
<không / mô tả chính xác chỗ code thật khác đoạn BEFORE và đã xử lý thế nào>

### Phát sinh ngoài dự kiến
<không / mô tả + đã ghi vào FINDINGS.md dòng nào>
```

---

## Nhật ký

<!-- Thêm mục mới vào ĐÂY, mới nhất ở trên cùng -->
