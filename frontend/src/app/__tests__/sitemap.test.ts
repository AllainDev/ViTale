import sitemap from '../sitemap';
import { absUrl } from '../../lib/seo';
import { pathFor } from '../../lib/routes';

// Không gọi API thật lúc test (fetchAtBuild chỉ chạy khi build có API https).
jest.mock('../../lib/seo', () => ({ ...jest.requireActual('../../lib/seo'), fetchAtBuild: jest.fn(async () => null) }));

it('V4-22: sitemap có /en/premium và /vi/premium, không có trang đăng nhập / hồ sơ', async () => {
  const urls = (await sitemap()).map((p) => p.url);
  expect(urls).toEqual(expect.arrayContaining(['https://vitale.com.vn/en/premium', 'https://vitale.com.vn/vi/premium']));
  expect(urls).not.toContain(absUrl(pathFor('en', 'auth')));
  expect(urls).not.toContain(absUrl(pathFor('vi', 'profile')));
});
