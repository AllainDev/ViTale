// V3-21: ghi public/version.json (commit + thời gian build) để trang Sức khoẻ hệ thống biết bản frontend đang chạy.
import { execSync } from 'node:child_process';
import { writeFileSync } from 'node:fs';

let commit = process.env.CF_PAGES_COMMIT_SHA || process.env.GITHUB_SHA || '';
if (!commit) {
  try { commit = execSync('git rev-parse HEAD', { stdio: ['ignore', 'pipe', 'ignore'] }).toString().trim(); } catch { commit = 'unknown'; }
}
const info = { commit: commit.slice(0, 7), builtAt: new Date().toISOString() };
writeFileSync(new URL('../public/version.json', import.meta.url), JSON.stringify(info) + '\n');
console.log('version.json', info);
