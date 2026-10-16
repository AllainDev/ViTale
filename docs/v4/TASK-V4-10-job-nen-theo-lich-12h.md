# TASK-V4-10 — Trang Sức khoẻ khớp lịch đo 12 giờ, bỏ job dọn chạy theo mỗi lần khởi động

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V4-00 (workflow 12 giờ), V4-06 (dọn traveler nằm trong `RunOnceAsync`) |
| Effort | L |
| Xử lý | P5 |
| Skill | `backend-patterns`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
1. Ô "Job nền" ở trang admin Sức khoẻ **xanh** khi snapshot gần nhất cách ≤ 24 giờ (lịch 12 giờ × 2), vàng khi > 24 giờ. Nhãn "Đo sức khoẻ (12 giờ)".
2. Dọn dữ liệu cũ chỉ chạy qua đường snapshot (đã có: `HealthSnapshotService` gọi `MaintenanceCleanupService.RunOnceAsync` khi lần dọn trước > 24 giờ). Không còn chạy 1 phút sau **mỗi lần** Cloud Run khởi động lạnh.
3. `SubscriptionExpirationBackgroundService` giữ nguyên.

## 2. Hiện trạng (đã xác minh)
- `backend/Infrastructure/Services/Health/DatabaseProbes.cs` `JobsProbe.Jobs` (~dòng 142–146): `(SnapshotJob, 10 phút, "Đo sức khoẻ (10 phút)")`, `(CleanupJob, 24 giờ, "Dọn dữ liệu cũ (24 giờ)")`; trễ khi `age > every * 2`.
- `backend/Infrastructure/Services/MaintenanceCleanupService.cs`: kế thừa `BackgroundService`, `ExecuteAsync` đợi 1 phút rồi `RunOnceAsync` mỗi 24 giờ. Cloud Run `min=0` ⇒ mỗi lần khởi động lạnh lại dọn 1 lần (thêm việc cho Neon, không ghi `JobRuns`).
- `backend/WebApi/Program.cs` dòng ~167: `builder.Services.AddHostedService<MaintenanceCleanupService>();`.
- `HealthSnapshotService.cs` dòng ~74: `new MaintenanceCleanupService(scopes, loggers.CreateLogger<MaintenanceCleanupService>()).RunOnceAsync(ct)` — tự tạo, không lấy từ DI.
- `backend/WebApi.IntegrationTests/ErrorLoggingTests.cs` ~dòng 188: lấy service qua `GetServices<IHostedService>().OfType<MaintenanceCleanupService>().Single()`. `SystemHealthTests.cs` ~dòng 131 kiểm có 2 job.

## 3. Phạm vi file
`DatabaseProbes.cs`, `MaintenanceCleanupService.cs`, `Program.cs`, `ErrorLoggingTests.cs`, test mới trong `backend/Application.Tests` hoặc `WebApi.IntegrationTests` cho `JobsProbe` (chọn nơi đã có test probe khác — `grep -rn "Probe" backend/*Tests* -l`), `docs/v4/PROGRESS.md`.

## 4. Các bước
1. `JobsProbe.Jobs`: dòng snapshot ⇒ `(HealthSnapshotService.SnapshotJob, TimeSpan.FromHours(12), "Đo sức khoẻ (12 giờ)")`. Dòng dọn giữ nguyên. Dòng hiển thị `cách đây {phút} phút`: nếu ≥ 120 phút thì hiện theo giờ (`cách đây {Math.Round(age.TotalHours)} giờ`).
2. `MaintenanceCleanupService`: bỏ kế thừa `BackgroundService` và xoá `ExecuteAsync` (giữ constructor, `RunOnceAsync`, mọi bước dọn). Sửa chú thích đầu lớp: "Chạy qua HealthSnapshotService (workflow 12 giờ), khi lần dọn trước > 24 giờ."
3. `Program.cs`: xoá dòng `AddHostedService<MaintenanceCleanupService>()`.
4. `ErrorLoggingTests`: tạo trực tiếp `new MaintenanceCleanupService(_factory.Services.GetRequiredService<IServiceScopeFactory>(), NullLogger<MaintenanceCleanupService>.Instance)` rồi `RunOnceAsync`. Mọi test khác lấy qua `IHostedService` (tìm `OfType<MaintenanceCleanupService>`) sửa cùng cách.
5. Test `JobsProbe`: chèn `JobRuns` snapshot OK cách 11 giờ + cleanup OK cách 20 giờ ⇒ `Ok`; snapshot cách 25 giờ ⇒ `Warn`; 2 snapshot gần nhất đều lỗi ⇒ `Crit`.

## 5. Test
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~Health\|FullyQualifiedName~ErrorLogging\|FullyQualifiedName~JobsProbe"` | PASS |
| `scripts/verify.ps1` | PASS |

## 6. Kiểm chứng
Sau deploy + 1 lần Run workflow: trang admin Sức khoẻ ⇒ "Job nền" xanh, dòng "Đo sức khoẻ (12 giờ): OK cách đây 0 phút".

## 7. Việc chủ dự án làm tay
Deploy BE; Actions → health-snapshot → Run workflow; xem trang Sức khoẻ.

## 8. Commit
`fix(health): V4-10 job nền theo lịch đo 12 giờ, bỏ dọn dẹp mỗi lần khởi động`
