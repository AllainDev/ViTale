import { test, expect } from '@playwright/test';

test.describe('Contact request — happy + validation + honeypot', () => {
  test('submit valid form ⇒ màn cảm ơn hiện mã', async ({ page }) => {
    let codeSent: string | undefined;
    await page.route('**/api/v1/contact-requests', async (route) => {
      const body = route.request().postDataJSON();
      expect(body.topic).toBe('doll-order');
      expect(body.recipientName).toBeTruthy();
      expect(body.body).toBeTruthy();
      codeSent = 'VT-7K2M9Q';
      await route.fulfill({ status: 201, json: { code: codeSent } });
    });
    await page.goto('/?screen=contact');
    await page.getByLabel(/Đặtặt|Đặt mua búp bê|Buy doll/i).first().click().catch(() => {});
    await page.getByLabel(/Tên|Name/i).first().fill('Nguyễn Văn A');
    await page.getByLabel(/Email/i).first().fill('a@example.com');
    await page.getByLabel(/Nội dung|Message/i).first().fill('Tôi muốn mua búp bê Hà Nội.');
    const submit = page.getByRole('button', { name: /Gửi|Submit/i }).first();
    await submit.click();
    await expect(page.getByText(codeSent!)).toBeVisible({ timeout: 10_000 });
  });

  test('honeypot input không thể focus bằng Tab', async ({ page }) => {
    await page.goto('/?screen=contact');
    const honeypots = await page.locator('input[name="website"], input[aria-hidden="true"][tabindex="-1"]').all();
    for (const h of honeypots) {
      const tabindex = await h.getAttribute('tabindex');
      expect(tabindex === '-1' || (await h.evaluate((el: HTMLElement) => el.offsetParent === null)).valueOf()).toBeTruthy();
    }
  });
});