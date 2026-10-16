// FINDINGS V4-010: `next dev` biên dịch mỗi trang ở lần mở đầu (có khi > 15 s) ⇒ test đầu tiên chuyển tới trang đó hết giờ
// (vd đăng xuất ⇒ /vi/discover). Playwright dựng webServer TRƯỚC globalSetup ⇒ mở trước các trang test hay chuyển tới.
export default async function globalSetup() {
  if (process.env.PLAYWRIGHT_BASE_URL) return; // server có sẵn (đã build) — không cần làm nóng
  for (const path of ['/vi', '/vi/discover', '/vi/login', '/en', '/en/login']) {
    await fetch(`http://localhost:3000${path}`).catch(() => undefined);
  }
}
