# TASK-03 — Sửa 2 unit test sai contract + 1 assert vô nghĩa

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Nền tảng |
| **Phụ thuộc** | Không |
| **Ước lượng** | 20 phút |

> 📌 Phải làm **trước** mọi task khác (trừ TASK-01, 02). Nếu còn test fail sẵn, không phân biệt được "fail do mình vừa sửa" hay "fail từ trước".

---

## 1. Vấn đề

`backend/Application.Tests/Services/ChatProviderChainTests.cs` có 2 test đang **FAIL** vì kỳ vọng sai so với implementation:

`ChatProviderChain.CompleteAsync` (xem `Infrastructure/Services/ChatProviderChain.cs`):
- Dòng 49: lỗi **không retry được** → bọc lại thành `AiServiceException`.
- Dòng 56: **mọi provider fail** → ném `AiServiceException`.
- **Không bao giờ** ném `AggregateException`, cũng không để `ArgumentException` lọt ra ngoài.

`ChatPromptBuilderTests.cs` dòng 107: `Assert.EndsWith(prompt.Trim(), prompt.Trim());` — so một chuỗi với chính nó, **luôn PASS**, không kiểm tra gì cả.

---

## 2. File bị ảnh hưởng

- `backend/Application.Tests/Services/ChatProviderChainTests.cs`
- `backend/Application.Tests/Services/ChatPromptBuilderTests.cs`

---

## 3. Các bước thực hiện

### Bước 3.1 — Thêm `using Domain.Exceptions;` vào `ChatProviderChainTests.cs`

Mở file, xem khối `using` ở đầu. Nếu **chưa có** dòng `using Domain.Exceptions;` thì thêm vào cuối khối `using`.

### Bước 3.2 — Sửa test `CompleteAsync_ThrowsAggregate_WhenAllProvidersFail`

**BEFORE**:
```csharp
    [Fact]
    public async Task CompleteAsync_ThrowsAggregate_WhenAllProvidersFail()
    {
        var p1 = new FakeProvider("p1", 0, _ => throw new HttpRequestException("fail1"));
        var p2 = new FakeProvider("p2", 1, _ => throw new HttpRequestException("fail2"));
        var chain = new ChatProviderChain(new[] { p1, p2 }, NullLogger<ChatProviderChain>.Instance);

        await Assert.ThrowsAsync<AggregateException>(() =>
            chain.CompleteAsync(new ChatCompletionRequest(
                "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7)));
    }
```

**AFTER**:
```csharp
    [Fact]
    public async Task CompleteAsync_ThrowsAiServiceException_WhenAllProvidersFail()
    {
        var p1 = new FakeProvider("p1", 0, _ => throw new HttpRequestException("fail1"));
        var p2 = new FakeProvider("p2", 1, _ => throw new HttpRequestException("fail2"));
        var chain = new ChatProviderChain(new[] { p1, p2 }, NullLogger<ChatProviderChain>.Instance);

        var ex = await Assert.ThrowsAsync<AiServiceException>(() =>
            chain.CompleteAsync(new ChatCompletionRequest(
                "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7)));

        // Cả hai provider đều phải được thử trước khi bỏ cuộc
        Assert.Equal(1, p1.CallCount);
        Assert.Equal(1, p2.CallCount);
        Assert.Contains("All AI providers are currently unavailable", ex.Message);
    }
```

> `new HttpRequestException("fail1")` có `StatusCode == null` → `IsRetryable` trả `true` → chain fallback qua p2 → cả hai fail → ném `AiServiceException`.

### Bước 3.3 — Sửa test `CompleteAsync_DoesNotFallback_OnNonRetryableError`

**BEFORE**:
```csharp
    [Fact]
    public async Task CompleteAsync_DoesNotFallback_OnNonRetryableError()
    {
        var primary = new FakeProvider("primary", 0, _ => throw new ArgumentException("bad arg"));
        var fallback = new FakeProvider("fallback", 1);
        var chain = new ChatProviderChain(new[] { primary, fallback }, NullLogger<ChatProviderChain>.Instance);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            chain.CompleteAsync(new ChatCompletionRequest(
                "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7)));
        Assert.Equal(0, fallback.CallCount);
    }
```

**AFTER**:
```csharp
    [Fact]
    public async Task CompleteAsync_DoesNotFallback_OnNonRetryableError()
    {
        var primary = new FakeProvider("primary", 0, _ => throw new ArgumentException("bad arg"));
        var fallback = new FakeProvider("fallback", 1);
        var chain = new ChatProviderChain(new[] { primary, fallback }, NullLogger<ChatProviderChain>.Instance);

        // Lỗi non-retryable được bọc thành AiServiceException và DỪNG NGAY,
        // provider fallback không được gọi.
        var ex = await Assert.ThrowsAsync<AiServiceException>(() =>
            chain.CompleteAsync(new ChatCompletionRequest(
                "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7)));

        Assert.Equal(1, primary.CallCount);
        Assert.Equal(0, fallback.CallCount);
        Assert.Contains("primary", ex.Message);
    }
```

### Bước 3.4 — Sửa assert vô nghĩa trong `ChatPromptBuilderTests.cs`

**BEFORE** (dòng 100–109):
```csharp
    [Fact]
    public async Task BuildSystemPrompt_AlwaysEndsWithSafetyRails()
    {
        var sut = MakeSut();
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("x", "en", null, null, null),
            CancellationToken.None);

        // Safety rails should be near the end
        Assert.EndsWith(prompt.Trim(), prompt.Trim());
        Assert.Contains("Safety", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CHỈ trả lời về Hà Nội", prompt);
    }
```

**AFTER**:
```csharp
    [Fact]
    public async Task BuildSystemPrompt_AlwaysEndsWithSafetyRails()
    {
        var sut = MakeSut();
        var prompt = await sut.BuildSystemPromptAsync(
            new ChatPromptContext("x", "en", null, null, null),
            CancellationToken.None);

        Assert.Contains("Safety", prompt, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CHỈ trả lời về Hà Nội", prompt);

        // "Safety rails ở gần cuối" = nằm trong 30% cuối của prompt.
        // Assert cũ (EndsWith(x, x)) luôn đúng nên không kiểm chứng được gì.
        var safetyIndex = prompt.IndexOf("CHỈ trả lời về Hà Nội", StringComparison.Ordinal);
        Assert.True(
            safetyIndex > prompt.Length * 0.7,
            $"Safety rails phải nằm ở phần cuối prompt. Vị trí thực tế: {safetyIndex}/{prompt.Length}");
    }
```

> ⚠️ Nếu assert mới FAIL, tức là safety rails **không** nằm ở cuối prompt. **Không được nới lỏng ngưỡng để test pass.** Ghi vào `FINDINGS.md` và báo người dùng — đó là lỗi thật ở `ChatPromptBuilder`, nằm ngoài phạm vi TASK này.

---

## 4. Bẫy phải tránh

- ❌ **Không** sửa `ChatProviderChain.cs` để khớp test. Implementation đang đúng (bọc lỗi thành `AiServiceException` để middleware trả 503 — đúng như doc-comment của class).
- ❌ **Không** đổi tên `FakeProvider` hay sửa helper class trong test file.
- ❌ **Không** dùng `[Fact(Skip = "...")]` để né. Skip = che giấu lỗi.
- ⚠️ 8 test trong `HanoiKnowledgeServiceTests.cs` vẫn sẽ FAIL nếu Postgres chưa chạy — **đó là chuyện của TASK-17**, không phải của TASK này. Trước khi verify, khởi động DB: `docker compose up -d db`.

---

## 5. Rollback

```powershell
git checkout -- backend/Application.Tests/Services/ChatProviderChainTests.cs `
                backend/Application.Tests/Services/ChatPromptBuilderTests.cs
```

---

## 6. Kiểm chứng (Verify)

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose up -d db
Start-Sleep -Seconds 10

cd backend
dotnet build backend.slnx
# → 0 Error(s)

dotnet test Application.Tests/Application.Tests.csproj --filter "FullyQualifiedName~ChatProviderChainTests"
# → Passed! 4 passed, 0 failed  (hoặc đúng tổng số test trong file, 0 failed)

dotnet test Application.Tests/Application.Tests.csproj --filter "FullyQualifiedName~ChatPromptBuilderTests"
# → 0 failed

dotnet test Application.Tests/Application.Tests.csproj
# → chỉ còn các test HanoiKnowledgeServiceTests fail (nếu DB chưa seed) — ghi lại con số
```

So với `_baseline-test.txt`: **số failed phải giảm ít nhất 2**.

---

## 7. Commit

```
test(chat): align provider-chain tests with actual exception contract

ChatProviderChain wraps every failure into AiServiceException (so the
exception middleware can map it to HTTP 503), but the tests asserted
AggregateException and a raw ArgumentException, so both failed.

- Assert AiServiceException and verify per-provider call counts
- Replace the tautological Assert.EndsWith(x, x) in ChatPromptBuilderTests
  with a real "safety rails are in the last 30%" check

Refs: BASELINE B6
```
