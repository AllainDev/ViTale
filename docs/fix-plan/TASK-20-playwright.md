# TASK-20 — Playwright: route `/showcase`, `data-testid`, artifacts, chờ theo điều kiện

| | |
|---|---|
| **Mức độ** | 🟡 MEDIUM |
| **Nhóm** | Test |
| **Phụ thuộc** | Không |
| **Ước lượng** | 2 giờ |

---

## 1. Vấn đề

`frontend/e2e/showcase.spec.ts` có 4 lỗi cùng lúc:

| Dòng | Vấn đề | Mức |
|---|---|---|
| 6 | `page.goto('/showcase')` — **route không tồn tại**. `frontend/src/app/` chỉ có `admin/`, `auth/`, `page.tsx`. Test **luôn fail 404** | MEDIUM-7 |
| 18 | `page.locator('.group.relative.bg-white')` — selector bám vào class Tailwind. Đổi `bg-white` → `bg-slate-50` là test vỡ, dù UI vẫn đúng | MEDIUM-5 |
| 21 | `toBeVisible({ timeout: 10000 })` — chờ mù 10 giây thay vì chờ đúng điều kiện. Backend chậm hơn 10s ⇒ flaky; nhanh hơn ⇒ lãng phí | MEDIUM-6 |
| 24 | `.font-bold.text-blue-600` — lại một selector bám class | MEDIUM-5 |

`frontend/playwright.config.ts` thiếu:
- `screenshot` / `video` khi fail ⇒ CI đỏ mà không có bằng chứng gì để điều tra (MEDIUM-8)
- `webServer.timeout` ⇒ dùng mặc định 60s, không đủ cho `next dev` lần đầu biên dịch

---

## 2. File bị ảnh hưởng

- `frontend/playwright.config.ts`
- `frontend/e2e/showcase.spec.ts`
- Component hiển thị danh sách sản phẩm (xác định ở Bước 3.1)
- `frontend/src/app/showcase/page.tsx` — **chỉ tạo nếu chọn Phương án A**

---

## 3. Các bước thực hiện

### Bước 3.1 — Xác định màn hình sản phẩm đang nằm ở đâu

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
Select-String -Path src\**\*.tsx -Pattern "Khám Phá Sản Phẩm" | Where-Object { $_.Path -notmatch "node_modules" }
Select-String -Path src\**\*.tsx -Pattern "group relative bg-white" | Where-Object { $_.Path -notmatch "node_modules" }
Select-String -Path src\**\*.ts,src\**\*.tsx -Pattern "collections" | Where-Object { $_.Path -notmatch "node_modules" }
```

Ghi kết quả vào `docs/fix-plan/FINDINGS.md`. Ứng dụng dùng điều hướng theo state với query param `?screen=` (xem `CanvasWrapper.tsx` dòng 31–53), nên màn hình sản phẩm gần như chắc chắn là một giá trị của `ActiveScreen`.

### Bước 3.2 — Chọn phương án

**Phương án A — tạo route `/showcase` thật** (chọn nếu sản phẩm thực sự cần một URL chia sẻ được cho trang sản phẩm):

Tạo `frontend/src/app/showcase/page.tsx` redirect sang màn hình tương ứng:

```tsx
import { redirect } from 'next/navigation';

/// URL chia sẻ được cho danh mục sản phẩm.
/// Ứng dụng điều hướng bằng query param ?screen= trên trang chủ (xem CanvasWrapper),
/// nên trang này chỉ chuyển hướng sang đó.
export default function ShowcasePage() {
  redirect('/?screen=collections');   // ← thay 'collections' bằng giá trị ActiveScreen tìm được ở Bước 3.1
}
```

**Phương án B — sửa test trỏ vào route thật** (chọn nếu `/showcase` chỉ là tên bịa trong test):

```ts
await page.goto('/?screen=collections');   // ← giá trị thật từ Bước 3.1
```

> **Quy tắc chọn:** nếu Bước 3.1 tìm thấy một giá trị `ActiveScreen` hiển thị danh sách sản phẩm → **Phương án B** (không tạo route chỉ để test pass).
> Nếu không tìm thấy màn hình sản phẩm nào → màn hình chưa được xây; khi đó **KHÔNG** tạo route giả, mà đánh dấu `test.fixme()` kèm ghi chú và báo người dùng.

### Bước 3.3 — Thêm `data-testid` vào component sản phẩm

Mở component tìm được ở Bước 3.1, thêm 3 testid:

**BEFORE** (mẫu — dùng đúng markup thật của bạn):
```tsx
<div className="group relative bg-white rounded-2xl ...">
  <h3 className="...">{product.title}</h3>
  <span className="font-bold text-blue-600">{product.price}</span>
</div>
```
**AFTER**:
```tsx
<div data-testid="product-card" className="group relative bg-white rounded-2xl ...">
  <h3 data-testid="product-title" className="...">{product.title}</h3>
  <span data-testid="product-price" className="font-bold text-blue-600">{product.price}</span>
</div>
```

> `data-testid` là hợp đồng giữa code và test. Class Tailwind là chi tiết trình bày — đổi lúc nào cũng được mà không phá test.

### Bước 3.4 — GHI ĐÈ `frontend/e2e/showcase.spec.ts`

```ts
import { test, expect } from '@playwright/test';

test.describe('ViTale Showcase E2E Integration', () => {
  test('hiển thị danh sách sản phẩm lấy từ backend', async ({ page }) => {
    // Chờ ĐÚNG lời gọi API thay vì chờ mù theo thời gian.
    // waitForResponse phải được đăng ký TRƯỚC goto, nếu không sẽ lỡ response.
    const productsResponse = page.waitForResponse(
      (resp) => resp.url().includes('/api/v1/collections') && resp.status() === 200,
      { timeout: 30_000 }
    );

    await page.goto('/?screen=collections');   // ← khớp với phương án đã chọn ở Bước 3.2

    const response = await productsResponse;
    const products = await response.json();
    expect(Array.isArray(products)).toBe(true);

    await expect(page).toHaveTitle(/ViTale/);

    const header = page.getByRole('heading', { name: /Khám Phá Sản Phẩm/i });
    await expect(header).toBeVisible();

    // Selector ổn định thay cho class Tailwind
    const productCards = page.getByTestId('product-card');

    if (products.length === 0) {
      // Backend trả mảng rỗng là hợp lệ — phải hiện empty state, không phải lỗi
      await expect(productCards).toHaveCount(0);
      return;
    }

    await expect(productCards).toHaveCount(products.length);
    await expect(productCards.first()).toBeVisible();

    // Giá phải được định dạng theo tiền Việt
    await expect(productCards.first().getByTestId('product-price'))
      .toContainText(/₫|VND|\d/);
  });

  test('hiển thị được trên màn hình điện thoại', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/?screen=collections');

    await expect(page.getByRole('heading', { name: /Khám Phá Sản Phẩm/i })).toBeVisible();

    // Không được tràn ngang trên mobile
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth + 1
    );
    expect(overflow, 'trang không được cuộn ngang trên mobile').toBe(false);
  });
});
```

### Bước 3.5 — GHI ĐÈ `frontend/playwright.config.ts`

```ts
import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,

  reporter: process.env.CI
    ? [['html', { open: 'never' }], ['list'], ['github']]
    : [['html', { open: 'never' }], ['list']],

  // Thời gian tối đa cho MỘT test
  timeout: 60_000,
  expect: { timeout: 10_000 },

  use: {
    baseURL: process.env.PLAYWRIGHT_BASE_URL ?? 'http://localhost:3000',

    // MEDIUM-8: giữ lại bằng chứng khi test fail — không còn CI đỏ mà mù thông tin
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
    trace: 'retain-on-failure',

    actionTimeout: 15_000,
    navigationTimeout: 30_000,
  },

  projects: [
    { name: 'chromium',      use: { ...devices['Desktop Chrome']  } },
    { name: 'firefox',       use: { ...devices['Desktop Firefox'] } },
    { name: 'webkit',        use: { ...devices['Desktop Safari']  } },
    { name: 'Mobile Chrome', use: { ...devices['Pixel 5']         } },
    { name: 'Mobile Safari', use: { ...devices['iPhone 12']       } },
  ],

  webServer: {
    command: 'npm run dev',
    url: 'http://localhost:3000',
    reuseExistingServer: !process.env.CI,
    // `next dev` lần đầu phải biên dịch — 60s mặc định thường không đủ
    timeout: 120_000,
    stdout: 'pipe',
    stderr: 'pipe',
  },
});
```

### Bước 3.6 — Bỏ qua artifact khỏi git

Thêm vào `frontend/.gitignore` (tạo file nếu chưa có):

```gitignore
playwright-report/
test-results/
blob-report/
playwright/.cache/
```

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Đăng ký `waitForResponse` **sau** `goto` | Lỡ mất response, test treo tới hết timeout | Đăng ký trước, `await` sau |
| Tạo route `/showcase` chỉ để test pass | Route chết trong sản phẩm thật | Theo quy tắc chọn ở Bước 3.2 |
| Đặt `data-testid` bằng chuỗi động | `getByTestId` không khớp | Dùng chuỗi tĩnh |
| Xoá `data-testid` khi refactor UI sau này | Test vỡ trở lại | Ghi chú trong component: đây là hợp đồng test |
| Chạy E2E khi backend chưa chạy | `waitForResponse` timeout 30s rồi fail | Khởi động backend trước (xem 6.2) |
| Nâng timeout để "cho test pass" | Che giấu vấn đề hiệu năng thật | Nếu vượt 30s, điều tra nguyên nhân |
| Commit `playwright-report/` | Repo phình vì video/ảnh | Bước 3.6 |
| Chạy 5 project cùng lúc ở máy dev | Chậm, tốn RAM | Dev dùng `--project=chromium` |

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- frontend/e2e frontend/playwright.config.ts frontend/src
Remove-Item -Recurse frontend/src/app/showcase -ErrorAction SilentlyContinue
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Cấu hình hợp lệ

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
npx tsc --noEmit
# → 0 error

npx playwright test --list
# → liệt kê 2 test × 5 project = 10 mục, không lỗi cú pháp
```

### 6.2 Chạy thật (cần backend + DB)

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose up -d db
Start-Sleep -Seconds 12
Start-Process powershell -ArgumentList "-NoExit","-Command","cd backend; dotnet run --project WebApi"
Start-Sleep -Seconds 25

cd frontend
npx playwright test --project=chromium
# → 2 passed
```

### 6.3 Selector không bám class (MEDIUM-5)

```powershell
Select-String -Path e2e\*.ts -Pattern "locator\('\."
# → phải RỖNG (không còn selector theo class CSS)

Select-String -Path e2e\*.ts -Pattern "getByTestId|getByRole"
# → phải CÓ
```

Kiểm tra ngược: đổi tạm class `bg-white` thành `bg-slate-50` trong component sản phẩm, chạy lại test → **vẫn PASS**. Sau đó hoàn lại.

### 6.4 Không còn chờ mù (MEDIUM-6)

```powershell
Select-String -Path e2e\*.ts -Pattern "toBeVisible\(\{ timeout"
# → phải RỖNG

Select-String -Path e2e\*.ts -Pattern "waitForResponse"
# → phải CÓ
```

### 6.5 Artifact thực sự được sinh khi fail (MEDIUM-8)

Sửa tạm một assertion cho sai (ví dụ đổi heading thành `/KhongTonTai/`), rồi:
```powershell
npx playwright test --project=chromium
Get-ChildItem -Recurse test-results | Select-Object Name
```
KỲ VỌNG: có file `.png` (screenshot), `.webm` (video) và `trace.zip`.
```powershell
npx playwright show-trace test-results\**\trace.zip
```
Sau đó **hoàn lại** assertion và chạy lại → PASS.

### 6.6 Route không còn 404 (MEDIUM-7)

```powershell
# Phương án A
curl.exe -i -L http://localhost:3000/showcase
# → 200 (sau redirect)

# Phương án B
curl.exe -i "http://localhost:3000/?screen=collections"
# → 200
```

### 6.7 Dọn dẹp

```powershell
Remove-Item -Recurse -Force test-results, playwright-report -ErrorAction SilentlyContinue
```

---

## 7. Commit

```
test(e2e): point the showcase spec at a real route and stabilise it

The spec navigated to /showcase, which does not exist under src/app, so it
failed with a 404 on every run. It also selected elements by Tailwind class
names and waited a blind 10 seconds instead of waiting for the products
request, and the config kept no screenshot, video or trace on failure.

- Target the real products screen (or add a thin /showcase route that
  redirects to it), per the decision rule in the task
- Add data-testid hooks and select by them instead of .group.relative.bg-white
- Wait on the /api/v1/collections response and assert the rendered card
  count matches the payload
- Add a mobile-viewport test that fails on horizontal overflow
- Config: screenshot/video/trace on failure, explicit timeouts, 120s
  webServer timeout for the first `next dev` compile
- Ignore playwright-report/ and test-results/

Refs: MEDIUM-5, MEDIUM-6, MEDIUM-7, MEDIUM-8
```
