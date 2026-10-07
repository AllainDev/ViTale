// Chat stability smoke test — không commit, dùng để verify nhanh.
// Đo: response time, console errors, text hiển thị, stuck words.
import { test, type ConsoleMessage } from '@playwright/test';

test('chat response: fast, stable, properly rendered', async ({ page }) => {
  const consoleErrors: string[] = [];
  const consoleWarnings: string[] = [];
  const pageErrors: string[] = [];
  const networkErrors: string[] = [];

  page.on('console', (msg: ConsoleMessage) => {
    if (msg.type() === 'error') consoleErrors.push(msg.text());
    if (msg.type() === 'warning') consoleWarnings.push(msg.text());
  });
  page.on('pageerror', (err) => pageErrors.push(err.message));
  page.on('response', (resp) => {
    if (resp.status() >= 400) networkErrors.push(`${resp.status()} ${resp.url()}`);
  });

  // 1. Open home — measure load time
  const t0 = Date.now();
  await page.goto('/');
  const tHomeLoaded = Date.now() - t0;

  await page.screenshot({ path: 'e2e/_artifacts/chat-1-home.png' });

  // 2. Click SIGN IN
  await page.locator('text=SIGN IN').first().click();
  await page.waitForTimeout(1000);
  await page.screenshot({ path: 'e2e/_artifacts/chat-2-signin.png' });

  // 3. Fill login form — dev account (seeded)
  // Field labels in en.ts
  await page.fill('input[type="email"]', 'dev@vitale.vn');
  await page.fill('input[type="password"]', 'DevPass123!');
  await page.locator('button[type="submit"]').filter({ hasText: /sign in|login/i }).first().click();

  // Wait for auth redirect (to profile)
  await page.waitForTimeout(3000);
  await page.screenshot({ path: 'e2e/_artifacts/chat-3-loggedin.png' });

  // 4. Navigate to 3D Guide (chat)
  await page.locator('text=3D GUIDE').first().click();
  await page.waitForTimeout(2000);
  await page.screenshot({ path: 'e2e/_artifacts/chat-4-guide.png' });

  // 5. Find chat input and send a message
  const chatInput = page.locator('textarea, input[placeholder*="Hanoi" i]').first();
  const hasInput = await chatInput.isVisible({ timeout: 5000 }).catch(() => false);

  if (!hasInput) {
    console.log('--- ABORT: no chat input found ---');
    console.log('Console errors:', consoleErrors.length);
    console.log('Page errors:', pageErrors.length);
    return;
  }

  const tSendStart = Date.now();
  // Clear any default placeholder text first
  await chatInput.click();
  await chatInput.fill('Quán cà phê trứng nào ngon nhất Hà Nội?');
  await chatInput.press('Enter');

  // Wait for new message to appear in the message list (data-testid="quota-indicator"
  // hoặc các message bubble có role user/assistant). Đợi user bubble xuất hiện
  // trước, rồi đợi assistant response.
  await page.waitForTimeout(2000); // cho request gửi đi + first token

  // Wait for stream to finish: đo text length của khung chat cho đến khi ổn định
  // 1.5s. Khung chat có data-testid hoặc là GlassChatPanel.
  const chatPanel = page.locator('[class*="glass"], [data-testid*="chat"], main').last();
  let lastLen = 0;
  let stableCount = 0;
  let finalText = '';
  for (let i = 0; i < 60; i++) {  // max 30s
    await page.waitForTimeout(500);
    const text = await chatPanel.innerText().catch(() => '');
    if (text.length > 0 && text.length === lastLen) {
      stableCount++;
      if (stableCount >= 3) {
        finalText = text;
        break;
      }
    } else {
      stableCount = 0;
      lastLen = text.length;
      finalText = text;
    }
  }
  const tFullResponse = Date.now() - tSendStart;

  await page.screenshot({ path: 'e2e/_artifacts/chat-5-response.png', fullPage: false });

  // 6. Count stuck words (heuristic: lowercase-Vietnamese-letter followed by
  //    lowercase-Vietnamese-letter where the second char starts a common Vietnamese word).
  // Simpler: look for known stuck patterns observed in baseline.
  const stuckPatterns = [
    /[a-zà-ỹ][A-ZÀ-Ỹ]/g,         // camelCase
    /(?:c|g|v|đ|ch|kh|ng|nh|ph|th|tr)(?=[a-zà-ỹ]{2,})/g, // rough — false positives high
  ];
  const camelCaseStuck = (finalText.match(stuckPatterns[0]) || []).length;

  // 7. Report
  console.log('\n=== METRICS ===');
  console.log('Home load:', tHomeLoaded, 'ms');
  console.log('Full response (stream end):', tFullResponse, 'ms');
  console.log('Visible text length:', finalText.length);
  console.log('CamelCase stuck words (heuristic):', camelCaseStuck);

  console.log('\n=== VISIBLE TEXT (first 500 chars) ===');
  console.log(finalText.slice(0, 500));

  console.log('\n=== ISSUES ===');
  console.log('Console errors:', consoleErrors.length);
  consoleErrors.slice(0, 5).forEach((e) => console.log('  -', e.slice(0, 250)));
  console.log('Console warnings:', consoleWarnings.length);
  consoleWarnings.slice(0, 3).forEach((e) => console.log('  -', e.slice(0, 200)));
  console.log('Page errors:', pageErrors.length);
  pageErrors.slice(0, 3).forEach((e) => console.log('  -', e.slice(0, 200)));
  console.log('Network errors:', networkErrors.length);
  networkErrors.slice(0, 5).forEach((e) => console.log('  -', e));

  // Save metrics to JSON for later aggregation
  const fs = await import('fs/promises');
  await fs.writeFile('e2e/_artifacts/chat-metrics.json', JSON.stringify({
    timestamp: new Date().toISOString(),
    homeLoadMs: tHomeLoaded,
    fullResponseMs: tFullResponse,
    visibleTextLength: finalText.length,
    camelCaseStuck,
    consoleErrors: consoleErrors.length,
    consoleWarnings: consoleWarnings.length,
    pageErrors: pageErrors.length,
    networkErrors: networkErrors.length,
    visibleTextSample: finalText.slice(0, 1000),
  }, null, 2));
});
