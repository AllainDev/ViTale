# TASK-18 — FluentAssertions 7.0.0 cho `Application.Tests`

| | |
|---|---|
| **Mức độ** | 🟡 MEDIUM |
| **Nhóm** | Test |
| **Phụ thuộc** | TASK-17 |
| **Ước lượng** | 1 giờ |

---

## 1. Vấn đề

`Domain.Tests` đã dùng `FluentAssertions 7.0.0`, nhưng `Application.Tests` vẫn dùng `Assert.*` của xUnit (37 lời gọi qua 3 file). Hai phong cách assertion trong cùng solution ⇒ lập trình viên phải nhớ hai bộ API, và thông báo lỗi của xUnit kém thông tin hơn hẳn.

So sánh thông báo lỗi khi test hỏng:

```
// xUnit
Assert.Equal() Failure: Values differ
Expected: primary
Actual:   fallback

// FluentAssertions
Expected result.ProviderName to be "primary" because the primary provider
should answer first, but found "fallback".
```

---

## 2. ⚠️ CẢNH BÁO GIẤY PHÉP — ĐỌC TRƯỚC KHI LÀM

**FluentAssertions từ phiên bản 8.0.0 trở đi chuyển sang giấy phép thương mại có phí** cho mục đích sử dụng thương mại. Phiên bản **7.0.0 là bản cuối dùng Apache 2.0 miễn phí**.

⇒ **BẮT BUỘC ghim đúng `Version="7.0.0"`.**
⇒ **CẤM** chạy `dotnet outdated`, `dotnet add package FluentAssertions` (không có `--version`), hay bất kỳ thao tác nào có thể nâng lên 8.x.

Nếu vô tình nâng lên 8.x, `dotnet build` **không báo lỗi** — vấn đề chỉ lộ ra khi bị kiểm tra pháp lý. Đây là lý do có mục kiểm chứng 6.1.

---

## 3. File bị ảnh hưởng

- `backend/Application.Tests/Application.Tests.csproj`
- `backend/Application.Tests/Services/ChatPromptBuilderTests.cs`
- `backend/Application.Tests/Services/ChatProviderChainTests.cs`
- `backend/Application.Tests/Services/HanoiKnowledgeServiceTests.cs`
- `backend/Application.Tests/Services/GamificationServiceTests.cs` (nếu TASK-13 đã tạo)
- `backend/Application.Tests/Services/CheckinServiceTests.cs` (nếu TASK-14 đã tạo)

---

## 4. Các bước thực hiện

### Bước 4.1 — Thêm package (ghim version)

**BEFORE**:
```xml
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="9.0.1" />
```
**AFTER**:
```xml
    <PackageReference Include="FluentAssertions" Version="7.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="9.0.1" />
```

### Bước 4.2 — Thêm global using

**BEFORE** (cuối file `.csproj`):
```xml
  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>
```
**AFTER**:
```xml
  <ItemGroup>
    <Using Include="Xunit" />
    <Using Include="FluentAssertions" />
  </ItemGroup>
```

> Nhờ đó không cần thêm `using FluentAssertions;` vào từng file test.

### Bước 4.3 — Bảng chuyển đổi assertion

Áp dụng **đúng** bảng này, không sáng tạo thêm:

| xUnit | FluentAssertions |
|---|---|
| `Assert.Equal(expected, actual)` | `actual.Should().Be(expected)` |
| `Assert.NotEqual(a, b)` | `b.Should().NotBe(a)` |
| `Assert.True(cond)` | `cond.Should().BeTrue()` |
| `Assert.True(cond, msg)` | `cond.Should().BeTrue(msg)` |
| `Assert.False(cond)` | `cond.Should().BeFalse()` |
| `Assert.Null(x)` | `x.Should().BeNull()` |
| `Assert.NotNull(x)` | `x.Should().NotBeNull()` |
| `Assert.Contains(sub, str)` | `str.Should().Contain(sub)` |
| `Assert.Contains(sub, str, StringComparison.OrdinalIgnoreCase)` | `str.Should().ContainEquivalentOf(sub)` |
| `Assert.DoesNotContain(sub, str)` | `str.Should().NotContain(sub)` |
| `Assert.Empty(collection)` | `collection.Should().BeEmpty()` |
| `Assert.NotEmpty(collection)` | `collection.Should().NotBeEmpty()` |
| `Assert.Single(collection)` | `collection.Should().ContainSingle()` |
| `Assert.Matches(pattern, str)` | `str.Should().MatchRegex(pattern)` |
| `Assert.Throws<T>(action)` | `action.Should().Throw<T>()` |
| `await Assert.ThrowsAsync<T>(fn)` | `await fn.Should().ThrowAsync<T>()` |

> ⚠️ Chú ý **thứ tự đảo ngược**: `Assert.Equal(expected, actual)` → `actual.Should().Be(expected)`.
> ⚠️ `Assert.Contains(sub, str)` cũng đảo: chuỗi bị kiểm tra đứng **sau** trong xUnit nhưng đứng **trước** trong FluentAssertions.

### Bước 4.4 — Ví dụ chuyển đổi đầy đủ

`ChatProviderChainTests.cs`:

**BEFORE**:
```csharp
        Assert.Equal("primary", result.ProviderName);
        Assert.Equal(1, primary.CallCount);
        Assert.Equal(0, fallback.CallCount);
```
**AFTER**:
```csharp
        result.ProviderName.Should().Be("primary");
        primary.CallCount.Should().Be(1);
        fallback.CallCount.Should().Be(0);
```

**BEFORE** (async throw, sau TASK-03):
```csharp
        var ex = await Assert.ThrowsAsync<AiServiceException>(() =>
            chain.CompleteAsync(new ChatCompletionRequest(
                "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7)));

        Assert.Contains("All AI providers are currently unavailable", ex.Message);
```
**AFTER**:
```csharp
        var act = () => chain.CompleteAsync(new ChatCompletionRequest(
            "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7));

        (await act.Should().ThrowAsync<AiServiceException>())
            .Which.Message.Should().Contain("All AI providers are currently unavailable");
```

`ChatPromptBuilderTests.cs`:

**BEFORE**:
```csharp
        Assert.Contains("Mai", prompt);
        Assert.Contains("Safety", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("VỊ TRÍ HIỆN TẠI", prompt);
```
**AFTER**:
```csharp
        prompt.Should().Contain("Mai");
        prompt.Should().ContainEquivalentOf("Safety");
        prompt.Should().NotContain("VỊ TRÍ HIỆN TẠI");
```

`HanoiKnowledgeServiceTests.cs`:

**BEFORE**:
```csharp
            Assert.Equal(2, results.Count);
            Assert.Equal("Pho", results[0].Topic);
            Assert.Single(viResults);
            Assert.Empty(results);
```
**AFTER**:
```csharp
            results.Should().HaveCount(2);
            results[0].Topic.Should().Be("Pho");
            viResults.Should().ContainSingle();
            results.Should().BeEmpty();
```

### Bước 4.5 — Thêm lý do (`because`) ở những assertion khó hiểu

FluentAssertions cho phép giải thích **vì sao** kỳ vọng như vậy. Thêm ở những chỗ logic không hiển nhiên:

```csharp
        result.NewLevel.Should().Be(1,
            "ngưỡng level 1 là 100 XP (công thức 100 × L^1.5)");

        fallback.CallCount.Should().Be(0,
            "lỗi non-retryable phải dừng chuỗi ngay, không fallback");
```

---

## 5. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Không ghim version ⇒ NuGet kéo 8.x | **Rủi ro pháp lý** (giấy phép thương mại có phí) | `Version="7.0.0"` + kiểm chứng 6.1 |
| Quên đảo thứ tự `expected`/`actual` | Test vẫn pass nhưng thông báo lỗi ngược nghĩa | Theo đúng bảng Bước 4.3 |
| Quên đảo thứ tự của `Assert.Contains` | Test kiểm tra sai chiều | Theo đúng bảng |
| `Assert.ThrowsAsync` → `Should().ThrowAsync()` mà quên `await` | Test **luôn pass**, không kiểm tra gì | Luôn `await act.Should().ThrowAsync<T>()` |
| Đổi cả logic test khi chuyển | Không còn biết test cũ đúng hay sai | Chuyển 1-1, chỉ đổi cú pháp |
| Thêm `using FluentAssertions;` trong khi đã có global using | Cảnh báo `using` thừa | Dựa vào `<Using Include>` ở Bước 4.2 |

---

## 6. Kiểm chứng (Verify)

### 6.1 Version đúng 7.0.0 (BẮT BUỘC — rủi ro pháp lý)

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet list backend.slnx package | Select-String "FluentAssertions"
```
KỲ VỌNG: **mọi** dòng đều hiện `7.0.0`.
❌ Nếu thấy `8.x` bất kỳ đâu → **sửa ngay** về `7.0.0` rồi `dotnet restore --force`.

```powershell
# Kiểm tra cả package đã resolve thật sự (không chỉ khai báo)
Get-ChildItem $env:USERPROFILE\.nuget\packages\fluentassertions -Directory | Select-Object Name
# → chỉ nên có thư mục 7.0.0
```

### 6.2 Không còn `Assert.` trong Application.Tests

```powershell
Select-String -Path Application.Tests\**\*.cs -Pattern "\bAssert\." |
  Where-Object { $_.Path -notmatch "\\(bin|obj)\\" }
# → phải RỖNG
```

### 6.3 Build + test

```powershell
dotnet build backend.slnx
# → 0 Error(s), 0 Warning(s) về using thừa

dotnet test Application.Tests/Application.Tests.csproj
# → số passed GIỐNG HỆT trước khi chuyển đổi, 0 failed
```

### 6.4 Thông báo lỗi thực sự tốt hơn

Sửa tạm một assertion cho sai (ví dụ `.Should().Be("wrong-value")`), chạy test, xem output:
```powershell
dotnet test Application.Tests/Application.Tests.csproj --filter "FullyQualifiedName~ChatProviderChainTests"
```
KỲ VỌNG: thông báo dạng `Expected result.ProviderName to be "wrong-value", but found "primary".`
Sau đó **hoàn lại** assertion cho đúng.

### 6.5 Không làm hỏng Domain.Tests

```powershell
dotnet test Domain.Tests/Domain.Tests.csproj
# → 0 failed (Domain.Tests đã dùng FluentAssertions 7.0.0 từ trước)
```

---

## 7. Commit

```
test: use FluentAssertions in Application.Tests

Domain.Tests already used FluentAssertions while Application.Tests used raw
xUnit asserts, so the solution carried two assertion styles and the xUnit
failure messages named neither the subject nor the reason.

- Add FluentAssertions pinned to 7.0.0 — the last Apache-2.0 release; 8.x
  moved to a paid commercial licence, so the version must not float
- Add a global using so test files stay clean
- Convert all Assert.* calls one-for-one; no test logic changed
- Add `because` reasons on the non-obvious expectations

Refs: MEDIUM-9
```
