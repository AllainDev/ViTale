# TASK-15 — UUIDv7 cho PK + bỏ `HasMaxLength` (varchar → text)

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Database |
| **Phụ thuộc** | TASK-05 |
| **Ước lượng** | 2 giờ |

> ✅ Làm được vì dự án **chưa lên production** — không có dữ liệu thật cần bảo toàn.
> ⚠️ TASK này chỉ đổi **code**. Migration được sinh ở **TASK-16**.

---

## 1. Vấn đề

### 1a. UUID v4 ngẫu nhiên làm PK (HIGH-6)

27 chỗ trong `backend/Domain/Entities/*.cs` dùng `Guid.NewGuid()` — sinh UUID **v4 hoàn toàn ngẫu nhiên**. Hệ quả trên PostgreSQL:
- Mỗi INSERT rơi vào một trang B-tree ngẫu nhiên ⇒ **page split** liên tục.
- Index phình to, tỉ lệ lấp đầy trang thấp.
- Buffer cache phải giữ gần như toàn bộ index mới hiệu quả ⇒ tốn RAM.
- INSERT chậm dần khi bảng lớn.

`Guid.CreateVersion7()` (có sẵn .NET 9+, dự án chạy .NET 10) sinh **UUIDv7**: 48 bit đầu là timestamp Unix ms ⇒ giá trị **tăng dần theo thời gian** ⇒ INSERT luôn rơi vào trang cuối, không phân mảnh. Vẫn là kiểu `uuid` 128 bit, **không cần đổi schema**, vẫn khó đoán.

### 1b. `HasMaxLength` thừa trên PostgreSQL (MEDIUM-2)

36 lời gọi `HasMaxLength(n)` trong `ApplicationDbContext.cs` sinh ra `varchar(n)`. Trên PostgreSQL, `varchar(n)` **không tiết kiệm dung lượng** so với `text` (cùng cách lưu varlena) nhưng:
- Thêm chi phí kiểm tra độ dài mỗi lần ghi.
- Muốn nới độ dài phải `ALTER TABLE` (khoá bảng).
- Đã có validation ở tầng FluentValidation rồi ⇒ trùng lặp.

---

## 2. File bị ảnh hưởng

- `backend/Domain/Entities/*.cs` (mọi file có `Guid.NewGuid()`)
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs`
- `backend/Infrastructure/Persistence/DatabaseSeeder.cs` (nếu có `Guid.NewGuid()`)

---

## 3. Các bước thực hiện

### Bước 3.1 — Liệt kê trước khi sửa

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
Select-String -Path Domain\Entities\*.cs -Pattern "Guid.NewGuid\(\)" | Format-Table LineNumber, Filename, Line -AutoSize
```
Lưu output vào `docs/fix-plan/_task15-before.txt` để đối chiếu.

### Bước 3.2 — Đổi `Guid.NewGuid()` → `Guid.CreateVersion7()` trong Domain/Entities

Sửa **từng file**, chỉ ở những chỗ gán cho property `Id` trong factory method.

Ví dụ `Domain/Entities/UserStamp.cs`:

**BEFORE**:
```csharp
        return new UserStamp
        {
            Id = Guid.NewGuid(),
```
**AFTER**:
```csharp
        return new UserStamp
        {
            Id = Guid.CreateVersion7(),
```

Áp dụng cùng cách cho mọi entity. Có thể dùng lệnh hàng loạt (chỉ trong `Domain\Entities`):

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend\Domain\Entities
Get-ChildItem *.cs | ForEach-Object {
    (Get-Content $_.FullName -Raw) -replace 'Guid\.NewGuid\(\)', 'Guid.CreateVersion7()' |
        Set-Content $_.FullName -NoNewline -Encoding utf8
}
```

⚠️ **Sau lệnh hàng loạt, BẮT BUỘC kiểm tra lại từng thay đổi bằng `git diff`.** Nếu có chỗ nào `Guid.NewGuid()` được dùng làm giá trị tạm hoặc token ngẫu nhiên (không phải PK) thì **hoàn lại chỗ đó** — UUIDv7 để lộ thời điểm sinh, không phù hợp cho giá trị cần bí mật.

```powershell
cd C:\Users\Admin\Desktop\ViTale
git diff backend/Domain/Entities
```

### Bước 3.3 — Kiểm tra các nơi khác

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
Select-String -Path Infrastructure\**\*.cs, Application\**\*.cs, WebApi\**\*.cs -Pattern "Guid.NewGuid\(\)" |
  Where-Object { $_.Path -notmatch "\\(bin|obj)\\" }
```

Quy tắc xử lý:
- `Id` của entity → đổi sang `Guid.CreateVersion7()`
- Giá trị dùng trong **test** → giữ `Guid.NewGuid()` (không quan trọng)
- Token / secret / giá trị cần bí mật → **giữ `Guid.NewGuid()`**, hoặc tốt hơn là dùng `RandomNumberGenerator`

### Bước 3.4 — Bỏ `HasMaxLength` khỏi `ApplicationDbContext.cs`

Xoá **mọi** lời gọi `.HasMaxLength(n)` nhưng **giữ nguyên** phần còn lại của chuỗi fluent.

Ví dụ:

**BEFORE**:
```csharp
            e.Property(x => x.AnonymousId).HasColumnName("anonymous_id").HasMaxLength(12);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            e.Property(x => x.OAuthUserId).HasColumnName("oauth_user_id").HasMaxLength(100);
```
**AFTER**:
```csharp
            e.Property(x => x.AnonymousId).HasColumnName("anonymous_id");
            e.Property(x => x.Email).HasColumnName("email").IsRequired();
            e.Property(x => x.OAuthUserId).HasColumnName("oauth_user_id");
```

Lệnh hỗ trợ (vẫn phải kiểm tra `git diff` sau đó):

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend\Infrastructure\Persistence
(Get-Content ApplicationDbContext.cs -Raw) -replace '\.HasMaxLength\(\d+\)', '' |
    Set-Content ApplicationDbContext.cs -NoNewline -Encoding utf8
```

```powershell
cd C:\Users\Admin\Desktop\ViTale
git diff backend/Infrastructure/Persistence/ApplicationDbContext.cs
```

Kiểm tra kỹ **không có dòng nào** bị hỏng thành `e.Property(x => x.Email).HasColumnName("email")IsRequired();` (mất dấu chấm).

### Bước 3.5 — Ngoại lệ: giữ `HasMaxLength` ở đâu?

Chỉ giữ ở nơi độ dài là **bất biến nghiệp vụ được DB bảo đảm**, hiện tại là:

| Property | Giữ? | Lý do |
|---|---|---|
| `RefreshToken.TokenHash` | **GIỮ `HasMaxLength(64)`** | SHA-256 hex luôn đúng 64 ký tự; ràng buộc này chặn dữ liệu rác và giữ index gọn |
| Mọi property còn lại | **BỎ** | Đã validate ở FluentValidation / factory method của entity |

Nếu lệnh ở Bước 3.4 đã xoá mất `HasMaxLength(64)` của `TokenHash`, **thêm lại**:
```csharp
            e.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
```

### Bước 3.6 — Không sinh migration ở TASK này

Sau khi đổi code, model snapshot sẽ **lệch** với DB. Điều đó là bình thường — **TASK-16** sẽ squash lại toàn bộ migration. **Không** chạy `dotnet ef migrations add` ở đây.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Dùng `Guid.CreateVersion7()` cho token bí mật | Lộ thời điểm sinh ⇒ dễ đoán | Chỉ đổi ở property `Id` |
| Đổi cả trong `*.Designer.cs` của migration cũ | Lịch sử migration bị bóp méo | Lệnh chỉ chạy trong `Domain\Entities` |
| Regex xoá `HasMaxLength` làm mất dấu chấm | Không build được | `git diff` sau khi chạy |
| Xoá `HasMaxLength` ở `RefreshToken.TokenHash` | Mất ràng buộc hữu ích | Bước 3.5 |
| Sinh migration tại TASK này | Migration lẻ tẻ + squash ở TASK-16 sẽ xung đột | Để TASK-16 lo |
| Đổi kiểu cột `Id` sang `bigint` | Phá mọi FK, mọi QR token đã in | **KHÔNG** đổi kiểu — UUIDv7 vẫn là `uuid` |

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- backend/Domain/Entities backend/Infrastructure/Persistence/ApplicationDbContext.cs
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Select-String -Path Domain\Entities\*.cs -Pattern "Guid.NewGuid\(\)"
# → phải RỖNG

Select-String -Path Infrastructure\Persistence\ApplicationDbContext.cs -Pattern "HasMaxLength"
# → chỉ còn ĐÚNG MỘT dòng: token_hash HasMaxLength(64)
```

### 6.2 UUIDv7 thực sự tăng dần theo thời gian (BẮT BUỘC)

Thêm vào `backend/Domain.Tests/Entities/`:

```csharp
namespace Domain.Tests.Entities;

public class UuidV7Tests
{
    [Fact]
    public void CreateVersion7_ProducesTimeOrderedGuids()
    {
        var ids = new List<Guid>();
        for (int i = 0; i < 200; i++)
        {
            ids.Add(Guid.CreateVersion7());
            if (i % 50 == 0) Thread.Sleep(2);
        }

        // So sánh theo thứ tự byte big-endian (đúng cách PostgreSQL sắp xếp uuid)
        var sorted = ids
            .OrderBy(g => Convert.ToHexString(g.ToByteArray(bigEndian: true)), StringComparer.Ordinal)
            .ToList();

        Assert.Equal(ids, sorted);
    }

    [Fact]
    public void CreateVersion7_SetsVersionNibbleTo7()
    {
        var bytes = Guid.CreateVersion7().ToByteArray(bigEndian: true);
        Assert.Equal(0x70, bytes[6] & 0xF0);
    }

    [Fact]
    public void CreateVersion7_IsUnique()
    {
        var set = new HashSet<Guid>();
        for (int i = 0; i < 10_000; i++)
            Assert.True(set.Add(Guid.CreateVersion7()));
    }
}
```

```powershell
dotnet test Domain.Tests/Domain.Tests.csproj --filter "FullyQualifiedName~UuidV7Tests"
# → Passed! 3 passed, 0 failed
```

### 6.3 Entity mới sinh ra UUIDv7

```csharp
// Thêm vào RefreshTokenTests hoặc một test tương đương cho entity bất kỳ
[Fact]
public void Issue_UsesUuidV7()
{
    var t = RefreshToken.Issue(Guid.NewGuid(), new string('A', 64), DateTime.UtcNow.AddDays(1), null);
    var bytes = t.Id.ToByteArray(bigEndian: true);
    Assert.Equal(0x70, bytes[6] & 0xF0);
}
```

### 6.4 Model snapshot đang lệch — ĐÚNG NHƯ DỰ KIẾN

```powershell
dotnet ef migrations has-pending-model-changes --project Infrastructure --startup-project WebApi
# → báo CÓ thay đổi chưa được migrate. Đây là kỳ vọng — TASK-16 sẽ xử lý.
```

### 6.5 Test cũ không hỏng

```powershell
dotnet test backend.slnx
# → số failed KHÔNG tăng
# ⚠️ Các test chạm DB thật sẽ vẫn dùng schema cũ (varchar) — chưa sao,
#    TASK-16 sẽ dựng lại schema.
```

---

## 7. Commit

```
perf(db): switch primary keys to UUIDv7 and drop varchar length caps

Every entity generated a random UUIDv4 primary key, so each INSERT landed on
a random B-tree page and forced page splits, inflating the indexes and
slowing inserts as tables grow. HasMaxLength also mapped 36 columns to
varchar(n), which buys nothing on PostgreSQL over text but costs a length
check on every write and an ALTER TABLE to widen.

- Guid.NewGuid() -> Guid.CreateVersion7() for entity ids (time-ordered,
  still a 128-bit uuid column, no schema change)
- Remove HasMaxLength everywhere except refresh_tokens.token_hash, where
  the fixed 64-char SHA-256 length is a real invariant
- Length validation stays where it belongs, in the FluentValidation layer

The regenerated migration lands in TASK-16.

Refs: HIGH-6, MEDIUM-2
```
