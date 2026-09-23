# TASK-00 — Sửa MiniMax provider để dùng làm nhà cung cấp AI chính

| | |
|---|---|
| **Mức độ** | 🟠 HIGH (chặn mọi bước verify chạm `/chat/message`) |
| **Nhóm** | Chuẩn bị môi trường |
| **Phụ thuộc** | Không |
| **Ước lượng** | 45 phút |

> Đánh số **00** vì đây là điều kiện để môi trường chạy được khi dùng MiniMax thay Groq.
> **Thứ tự thực thi thực tế:** TASK-01 (thu hồi secret, làm tay) → **TASK-00** → TASK-02 → TASK-03 → …

---

## 1. Vấn đề

`MiniMaxChatProvider` hiện tại **gọi sai URL và sẽ luôn trả 404**. Có 4 lỗi độc lập:

### Lỗi 1 — lặp `/v1` trong đường dẫn 🔴

`Infrastructure/Services/Providers/MiniMaxChatProvider.cs`:
```csharp
// dòng 33
_http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");   // → https://api.minimax.io/v1/
// dòng 78
var response = await _http.PostAsync("v1/chat/completions", ...);
```
`BaseAddress` đã kết thúc bằng `/v1/`, cộng thêm đường dẫn tương đối `v1/chat/completions`
→ **`https://api.minimax.io/v1/v1/chat/completions`** → 404.

So sánh với `GroqChatProvider` dòng 116 — nó post vào `"chat/completions"` (không có `v1/`) và chạy đúng. MiniMax provider chép thiếu chính xác chỗ này.

### Lỗi 2 — host mặc định đã cũ 🟠

`ChatProviderChainBuilder.cs` dòng 63–64 và `.env.example` dòng 27 đang để:
```
https://api.minimax.chat/v1
```
Base URL hiện hành của MiniMax OpenAI-compatible API là **`https://api.minimax.io/v1`**.

### Lỗi 3 — tên model đã lỗi thời 🟠

Mặc định là `MiniMax-Text-01`. Các model text hiện hành: `MiniMax-M3`, `MiniMax-M2.7`, `MiniMax-M2.5`, `MiniMax-M2.1`, `MiniMax-M2` (và biến thể `-highspeed`).

### Lỗi 4 — lỗi HTTP bị phân loại nhầm là "tạm thời" 🟡

Dòng 84:
```csharp
throw new HttpRequestException($"MiniMax API {response.StatusCode}: {err}");
```
Constructor này để `StatusCode = null`. `ChatProviderChain.IsRetryable` (dòng 65) coi `StatusCode is null` là **lỗi tầng mạng → được retry**. Hậu quả: API key sai (401) hay hết quota (429) bị đối xử như mất mạng — chain thử lại vô ích rồi báo "All AI providers are currently unavailable", che mất nguyên nhân thật.

### Lỗi 5 — `docker-compose.yml` không truyền biến MiniMax 🟠

Service `api` truyền `GROQ_API_KEY`, không có `MINIMAX_*` nào. Chạy bằng docker-compose sẽ không nạp được MiniMax.

### Lỗi 6 — model M2.x trả cả phần "suy nghĩ" vào câu trả lời 🟠

Với model dòng M2.x, API OpenAI-compatible của MiniMax mặc định đặt phần suy nghĩ của model **bên trong** `content`, bọc trong `<think>...</think>`. Không xử lý thì người dùng ViTale sẽ thấy nguyên đoạn suy luận nội bộ của Mai trong khung chat. Suy nghĩ không tắt được với M2.x; tham số `reasoning_split=true` chỉ **tách** nó sang trường `reasoning_details`.

→ Gửi `reasoning_split = true` trong body, và thêm `StripThinking()` làm lưới an toàn (Bước 3.1b).

> ⚠️ Token suy nghĩ vẫn tính vào `max_tokens`. `ChatController` đặt `MaxTokens: 800` — nếu câu trả lời bị cụt, đó là nguyên nhân. Ghi vào `FINDINGS.md`, không tự tăng trong TASK này.

### Lưu ý môi trường — app đọc `backend\WebApi\.env`, không phải `.env` ở gốc

`Program.cs` gọi `DotNetEnv.Env.Load()` — nó đọc `.env` ở **thư mục hiện tại của app** và **ghi đè** biến môi trường đã có. Repo có hai file:

| File | Ai dùng |
|---|---|
| `backend\WebApi\.env` | `dotnet run --project WebApi` |
| `.env` (gốc repo) | `docker compose` |

Hệ quả: đặt `$env:MINIMAX_API_KEY=...` trong PowerShell **không có tác dụng** — DotNetEnv ghi đè bằng giá trị trong file. Muốn đổi key để test, phải sửa `backend\WebApi\.env`.

Và nếu file đó có **cả** `GROQ_API_KEYS` lẫn `MINIMAX_API_KEY` thì **Groq được thử trước** (xem `FINDINGS.md` F-007) — test chat lúc đó là test Groq, không phải MiniMax. **Comment 3 dòng `GROQ_*` trong `backend\WebApi\.env` trước khi verify.**

---

## 2. File bị ảnh hưởng

| File | Thay đổi |
|---|---|
| `backend/Infrastructure/Services/Providers/MiniMaxChatProvider.cs` | Sửa đường dẫn + phân loại lỗi |
| `backend/Infrastructure/Services/ChatProviderChainBuilder.cs` | Sửa mặc định + cho phép bật tool calling |
| `.env.example` | Cập nhật khối MiniMax |
| `docker-compose.yml` | Truyền `MINIMAX_*` |

---

## 3. Các bước thực hiện

### Bước 3.1 — `MiniMaxChatProvider.cs`: sửa đường dẫn

**BEFORE** (dòng 77–85):
```csharp
        var json = JsonSerializer.Serialize(body);
        var response = await _http.PostAsync("v1/chat/completions",
            new StringContent(json, Encoding.UTF8, "application/json"), ct);

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"MiniMax API {response.StatusCode}: {err}");
        }
```

**AFTER**:
```csharp
        var json = JsonSerializer.Serialize(body);

        // BaseAddress đã kết thúc bằng ".../v1/" (xem constructor), nên đường dẫn
        // tương đối KHÔNG được lặp lại "v1/" — giống hệt GroqChatProvider.
        var response = await _http.PostAsync("chat/completions",
            new StringContent(json, Encoding.UTF8, "application/json"), ct);

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("MiniMax API {Status} at {Uri}: {Error}",
                (int)response.StatusCode, response.RequestMessage?.RequestUri, err);

            // Truyền StatusCode để ChatProviderChain.IsRetryable phân loại ĐÚNG:
            // lỗi HTTP (401/404/429) là non-retryable, không phải sự cố mạng.
            throw new HttpRequestException(
                $"MiniMax API {response.StatusCode}: {err}", null, response.StatusCode);
        }
```

### Bước 3.1b — `MiniMaxChatProvider.cs`: tách phần suy nghĩ (Lỗi 6)

Thêm `reasoning_split = true` vào object `body` (cuối danh sách thuộc tính):

```csharp
            max_tokens = req.MaxTokens,
            reasoning_split = true
```

Đổi dòng dựng kết quả:
```csharp
            Content: choice.message?.content ?? "",
```
thành:
```csharp
            Content: StripThinking(choice.message?.content),
```

Thêm helper ngay trên `private class MiniMaxResponse`:
```csharp
    private static string StripThinking(string? content)
    {
        if (string.IsNullOrEmpty(content)) return string.Empty;
        return System.Text.RegularExpressions.Regex
            .Replace(content, @"<think>[\s\S]*?</think>", string.Empty,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            .Trim();
    }
```

### Bước 3.2 — `MiniMaxChatProvider.cs`: log URL thật lúc khởi tạo

Thêm vào cuối constructor (sau dòng `SupportsToolCalling = supportsToolCalling;`):

```csharp
        _logger.LogInformation(
            "MiniMax provider '{Name}' ready: {BaseAddress} model={Model} tools={Tools}",
            _name, _http.BaseAddress, _model, SupportsToolCalling);
```

> Nhờ dòng này, chỉ cần nhìn log khởi động là biết URL đã đúng chưa — không phải đoán.

### Bước 3.3 — `ChatProviderChainBuilder.cs`: mặc định đúng + bật được tool calling

**BEFORE** (dòng 59–78):
```csharp
        // ── MiniMax (if enabled) ──
        var minimaxKey = Environment.GetEnvironmentVariable("MINIMAX_API_KEY");
        if (!string.IsNullOrWhiteSpace(minimaxKey))
        {
            var minimaxBaseUrl = Environment.GetEnvironmentVariable("MINIMAX_BASE_URL")
                                 ?? "https://api.minimax.chat/v1";
            var minimaxModel = Environment.GetEnvironmentVariable("MINIMAX_MODEL")
                               ?? "MiniMax-Text-01";

            providers.Add(new MiniMaxChatProvider(
                _httpFactory,
                _loggerFactory.CreateLogger<MiniMaxChatProvider>(),
                name: "minimax",
                apiKey: minimaxKey,
                baseUrl: minimaxBaseUrl,
                model: minimaxModel,
                priority: priority++,  // gets next priority number (last in .env = lowest number = primary)
                supportsToolCalling: false  // assume no tool support for MVP
            ));
        }
```

**AFTER**:
```csharp
        // ── MiniMax (if enabled) ──
        var minimaxKey = Environment.GetEnvironmentVariable("MINIMAX_API_KEY");
        if (!string.IsNullOrWhiteSpace(minimaxKey))
        {
            // Base URL OpenAI-compatible hiện hành của MiniMax.
            // Tài khoản khu vực khác có thể dùng host khác — override bằng MINIMAX_BASE_URL.
            var minimaxBaseUrl = Environment.GetEnvironmentVariable("MINIMAX_BASE_URL")
                                 ?? "https://api.minimax.io/v1";
            var minimaxModel = Environment.GetEnvironmentVariable("MINIMAX_MODEL")
                               ?? "MiniMax-M2.5";

            // Model dòng M2 trở lên CÓ hỗ trợ tool calling. Mặc định vẫn tắt cho an toàn;
            // đặt MINIMAX_SUPPORTS_TOOLS=true để bật luồng tool trong ChatController.
            var minimaxTools = string.Equals(
                Environment.GetEnvironmentVariable("MINIMAX_SUPPORTS_TOOLS"),
                "true", StringComparison.OrdinalIgnoreCase);

            providers.Add(new MiniMaxChatProvider(
                _httpFactory,
                _loggerFactory.CreateLogger<MiniMaxChatProvider>(),
                name: "minimax",
                apiKey: minimaxKey,
                baseUrl: minimaxBaseUrl,
                model: minimaxModel,
                priority: priority++,  // last in .env = lowest number = primary
                supportsToolCalling: minimaxTools
            ));
        }
```

> ⚠️ Nếu bật `MINIMAX_SUPPORTS_TOOLS=true` thì phải làm thêm Bước 3.4, nếu không tool sẽ bị bỏ im lặng.

### Bước 3.4 — (CHỈ khi bật tool calling) gửi `tools` trong request body

`MiniMaxChatProvider.CompleteAsync` hiện **không gửi** `req.Tools` và luôn trả `ToolCalls: Array.Empty<ToolCall>()`. Nếu để `MINIMAX_SUPPORTS_TOOLS=false` (mặc định) thì bỏ qua bước này.

Nếu muốn bật tool:

**BEFORE** (dòng 69–75):
```csharp
        object body = new
        {
            model = _model,
            messages,
            temperature = req.Temperature,
            max_tokens = req.MaxTokens
        };
```
**AFTER**:
```csharp
        object body = (SupportsToolCalling && req.Tools is { Count: > 0 })
            ? new
              {
                  model = _model,
                  messages,
                  temperature = req.Temperature,
                  max_tokens = req.MaxTokens,
                  tools = req.Tools,
                  tool_choice = "auto"
              }
            : (object)new
              {
                  model = _model,
                  messages,
                  temperature = req.Temperature,
                  max_tokens = req.MaxTokens
              };
```

Và đọc `tool_calls` từ response — mở `GroqChatProvider.cs`, **sao chép nguyên văn** phần parse `tool_calls` của nó sang `MiniMaxChatProvider` (cùng định dạng OpenAI-compatible). Không tự viết lại.

> 📌 **Khuyến nghị cho lần chạy đầu: để `MINIMAX_SUPPORTS_TOOLS` trống.** Chat vẫn trả lời được vì `ChatPromptBuilder` đã nhúng sẵn tri thức Hà Nội vào system prompt; chỉ mất các tool phụ. Bật tool là việc sau, khi luồng cơ bản đã chạy ổn.

### Bước 3.5 — `.env.example`

**BEFORE** (dòng 22–28 khoảng, khối AI):
```env
# ── AI SERVICES ──────────────────────────────────────────────
# Groq Cloud API key (for LLM chat + summarization)
GROQ_API_KEYS=gsk_...
#MINIMAX_API_KEY=eyJ_your_minimax_key_here
#MINIMAX_BASE_URL=https://api.minimax.chat/v1
#MINIMAX_MODEL=MiniMax-Text-01
```

**AFTER**:
```env
# ── AI SERVICES ──────────────────────────────────────────────
# Cần ÍT NHẤT MỘT trong hai nhà cung cấp dưới đây, nếu không API sẽ không khởi động
# ("No chat providers configured" — xem ChatProviderChainBuilder).
#
# Quy ước ưu tiên: nhà cung cấp ĐỨNG SAU trong file này là nhà cung cấp CHÍNH,
# đứng trước là dự phòng.

# --- Groq (tuỳ chọn) — nhiều key ngăn cách bằng dấu phẩy ---
#GROQ_API_KEYS=gsk_key1,gsk_key2
#GROQ_BASE_URL=https://api.groq.com/openai/v1
#GROQ_MODEL=llama-3.1-8b-instant

# --- MiniMax (đang dùng làm nhà cung cấp chính) ---
MINIMAX_API_KEY=your_minimax_api_key_here
MINIMAX_BASE_URL=https://api.minimax.io/v1
# Model hiện hành: MiniMax-M3 | MiniMax-M2.7 | MiniMax-M2.5 | MiniMax-M2.1 | MiniMax-M2
MINIMAX_MODEL=MiniMax-M2.5
# Bật luồng tool calling (chỉ bật SAU khi đã làm Bước 3.4 của TASK-00)
MINIMAX_SUPPORTS_TOOLS=false
```

### Bước 3.6 — `docker-compose.yml`

Trong khối `environment` của service `api`, **thay**:
```yaml
      GROQ_API_KEY: ${GROQ_API_KEY}
```
**bằng**:
```yaml
      GROQ_API_KEYS: ${GROQ_API_KEYS:-}
      GROQ_MODEL: ${GROQ_MODEL:-llama-3.1-8b-instant}
      MINIMAX_API_KEY: ${MINIMAX_API_KEY:-}
      MINIMAX_BASE_URL: ${MINIMAX_BASE_URL:-https://api.minimax.io/v1}
      MINIMAX_MODEL: ${MINIMAX_MODEL:-MiniMax-M2.5}
      MINIMAX_SUPPORTS_TOOLS: ${MINIMAX_SUPPORTS_TOOLS:-false}
```

> `${VAR:-}` cho phép để trống mà compose không cảnh báo. Đây cũng là phần sửa lỗi lệch tên `GROQ_API_KEY` → `GROQ_API_KEYS` đã nêu ở TASK-11 — làm ở đây thì TASK-11 chỉ cần kiểm tra lại.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Sửa `BaseAddress` thành không có `/v1` thay vì sửa đường dẫn | Lệch với `MINIMAX_BASE_URL` trong `.env` và với cách Groq làm | Sửa ở `PostAsync`, giữ nguyên constructor |
| Đặt `MINIMAX_BASE_URL=https://api.minimax.io` (thiếu `/v1`) | 404 trở lại | Base URL **phải** kết thúc bằng `/v1` |
| Đặt `MINIMAX_BASE_URL=https://api.minimax.io/v1/chat/completions` | Lặp đường dẫn | Chỉ tới `/v1` |
| Bật `MINIMAX_SUPPORTS_TOOLS=true` mà bỏ Bước 3.4 | `ChatController` gửi tool, provider **âm thầm bỏ**, câu trả lời kém chất lượng mà không báo lỗi | Để `false` cho tới khi làm xong 3.4 |
| Dùng tên model cũ `MiniMax-Text-01` | 400 `invalid model` | Dùng danh sách model hiện hành |
| Để cả `GROQ_API_KEYS` lẫn `MINIMAX_API_KEY` khi chỉ muốn test MiniMax | Groq thành provider chính (đứng trước = dự phòng, nhưng thứ tự do code quyết) — dễ nhầm lẫn khi đọc log | Comment hẳn dòng `GROQ_API_KEYS` khi chỉ test MiniMax |
| Commit `MINIMAX_API_KEY` vào `.env.example` | Lộ secret lần nữa | `.env.example` chỉ chứa placeholder |

### Ghi chú: lệch tài khoản theo khu vực

MiniMax có nhiều endpoint theo khu vực. Nếu `https://api.minimax.io/v1` trả 401/403 dù key đúng, mở console MiniMax của bạn, xem đúng base URL được cấp cho tài khoản đó, rồi đặt vào `MINIMAX_BASE_URL`. **Không đoán** — lấy từ console.

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- backend/Infrastructure/Services/Providers/MiniMaxChatProvider.cs `
                backend/Infrastructure/Services/ChatProviderChainBuilder.cs `
                .env.example docker-compose.yml
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Tĩnh

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Select-String -Path Infrastructure\Services\Providers\MiniMaxChatProvider.cs -Pattern 'PostAsync\("v1/'
# → phải RỖNG

Select-String -Path Infrastructure\Services\ChatProviderChainBuilder.cs -Pattern "minimax.chat|MiniMax-Text-01"
# → phải RỖNG
```

### 6.2 Gọi thẳng MiniMax API để xác nhận key + URL + model (làm TRƯỚC khi chạy app)

```powershell
.\scripts\test-minimax.ps1
```
Script đọc `MINIMAX_*` từ `backend\WebApi\.env` (file app thực sự dùng), **không in key**, gửi body qua file tạm để tránh lỗi escape dấu nháy, và giải thích từng mã lỗi.

KỲ VỌNG: `HTTP 200`, một câu trả lời tiếng Việt **không** có `<think>`, và dòng `PASS`.

> ⚠️ Không tự viết lại lệnh `curl` kiểu `-H 'Authorization: Bearer ' + $key`. Trong PowerShell, khi gọi chương trình ngoài, dấu `+` **không nối chuỗi** — nó truyền ba đối số rời nhau, header thành `Authorization: Bearer ` (rỗng) và **luôn nhận 401**, khiến bạn tưởng key sai.

| Nhận được | Nghĩa là |
|---|---|
| `404` | Sai base URL hoặc sai đường dẫn |
| `401` | Sai key, hoặc key thuộc khu vực khác |
| `400 invalid model` | Sai tên model — đổi `MINIMAX_MODEL` |
| `429` | Hết quota |

> **Nếu bước này fail thì đừng chạy app** — lỗi nằm ở tài khoản/URL, không phải ở code.

### 6.3 App khởi động và nhận đúng provider

Đặt trong `.env`: `MINIMAX_API_KEY`, `MINIMAX_BASE_URL`, `MINIMAX_MODEL`; **comment `GROQ_API_KEYS`**.

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet run --project WebApi
```
KỲ VỌNG trong log (nhờ Bước 3.2):
```
MiniMax provider 'minimax' ready: https://api.minimax.io/v1/ model=MiniMax-M2.5 tools=False
```
❌ Thấy `https://api.minimax.chat/v1/` ⇒ `.env` chưa được nạp hoặc còn giá trị cũ.

### 6.4 Endpoint chat trả lời thật

```powershell
$api = "http://localhost:5000/api/v1"
curl.exe -s -c c.txt -X POST "$api/auth/login" -H "Content-Type: application/json" `
  -d '{\"email\":\"dev@vitale.vn\",\"password\":\"DevPass123!\"}' | Out-Null

curl.exe -i -b c.txt -X POST "$api/chat/message" -H "Content-Type: application/json" `
  -d '{\"message\":\"Ho Guom o dau?\",\"languageCode\":\"vi-VN\"}'
```
KỲ VỌNG: `200` và body có `message` là câu trả lời tiếng Việt.

| Nhận được | Nguyên nhân |
|---|---|
| `503 AI_SERVICE_UNAVAILABLE` | Xem log server — thông báo lỗi thật của MiniMax nằm trong đó |
| `500` | Lỗi khác — TASK-02 phải đã xong thì mã lỗi mới chính xác |

### 6.5 Lỗi HTTP được phân loại đúng (Lỗi 4)

Sửa tạm `MINIMAX_API_KEY=sai-key-co-tinh` **trong `backend\WebApi\.env`** (không dùng `$env:` — DotNetEnv sẽ ghi đè), khởi động lại app, gọi lại `/chat/message`.

KỲ VỌNG trong log: `Provider minimax failed with non-retryable error` (**không** phải `failed (retryable), trying next provider`).
Sau đó trả `.env` về key thật.

### 6.6 docker-compose truyền đúng biến

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose config | Select-String "MINIMAX"
# → thấy đủ 4 biến MINIMAX_*, với giá trị thật (không phải chuỗi rỗng)
```

---

## 7. Commit

```
fix(chat): make the MiniMax provider actually reachable

MiniMaxChatProvider set BaseAddress to "<base>/v1/" and then POSTed to the
relative path "v1/chat/completions", producing /v1/v1/chat/completions — so
every request 404'd. The builder also defaulted to the old api.minimax.chat
host and the retired MiniMax-Text-01 model, and the provider threw
HttpRequestException without a StatusCode, which ChatProviderChain reads as a
network-level fault and retries — masking 401s and quota errors.

- POST to "chat/completions", matching GroqChatProvider
- Default to https://api.minimax.io/v1 and MiniMax-M2.5, both overridable
- Pass response.StatusCode so HTTP failures are classified non-retryable
- Log the resolved base address, model and tool support at startup
- Gate tool calling behind MINIMAX_SUPPORTS_TOOLS (off by default)
- Send reasoning_split=true and strip any <think> block so M2.x reasoning
  never reaches the user
- Pass MINIMAX_* through docker-compose and fix GROQ_API_KEY -> GROQ_API_KEYS
```
