/**
 * V4-07: sinh MP3 làm sẵn cho 3 câu demo + 2 câu chấm vàng (EN+VI) và bảng src/content/staticSpeech.ts.
 * Chạy trong frontend/ (PowerShell):
 *   $env:TTS_GEN_EMAIL="dev@vitale.vn"; $env:TTS_GEN_PASSWORD="<mật khẩu>"; npx --yes tsx scripts/gen-static-tts.ts
 * Tuỳ chọn: TTS_GEN_API (mặc định https://api.vitale.com.vn/api/v1).
 * Chạy lại khi đổi câu demo, nội dung chấm vàng hoặc giọng. Tốn ~5.300 ký tự TTS của tài khoản (trần 20.000/ngày).
 */
import fs from 'fs';
import path from 'path';
import { speechChunks } from '../src/lib/speechChunks';
import { DEMO_ANSWERS } from '../src/content/demoChat';

const API = (process.env.TTS_GEN_API || 'https://api.vitale.com.vn/api/v1').replace(/\/$/, '');
const EMAIL = process.env.TTS_GEN_EMAIL;
const PASSWORD = process.env.TTS_GEN_PASSWORD;
const ROOT = path.resolve(__dirname, '..');
const AUDIO_DIR = path.join(ROOT, 'public', 'audio', 'tts');
const TABLE = path.join(ROOT, 'src', 'content', 'staticSpeech.ts');

function fail(msg: string): never {
  console.error(`LỖI: ${msg}`);
  process.exit(1);
}

async function login(): Promise<string> {
  if (!EMAIL || !PASSWORD) fail('thiếu TTS_GEN_EMAIL / TTS_GEN_PASSWORD');
  const res = await fetch(`${API}/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email: EMAIL, password: PASSWORD }),
  });
  if (!res.ok) fail(`đăng nhập ${res.status}: ${await res.text()}`);
  const jwt = res.headers.getSetCookie().find((c) => c.startsWith('vitale_jwt='));
  if (!jwt) fail('đăng nhập không trả cookie vitale_jwt');
  return jwt.split(';')[0];
}

/** Ghép các sự kiện SSE `content` của câu chấm vàng — đúng chữ trình duyệt nhận. */
async function accessoryText(key: string, lang: string): Promise<string> {
  const res = await fetch(`${API}/chat/accessory/${key}?language=${lang}`);
  if (res.status === 404) fail(`chưa nạp dữ liệu chấm vàng (${key}/${lang}) — chạy docs/v4/sql/0.5-nap-cham-vang.sql trước`);
  if (!res.ok) fail(`chấm vàng ${key}/${lang}: ${res.status}`);
  let text = '';
  for (const block of (await res.text()).split('\n\n')) {
    const event = /^event: (.*)$/m.exec(block)?.[1];
    const data = /^data: (.*)$/m.exec(block)?.[1];
    if (event === 'content' && data) text += (JSON.parse(data) as { delta: string }).delta;
  }
  if (!text) fail(`chấm vàng ${key}/${lang} rỗng`);
  return text;
}

async function main() {
  const cookie = await login();
  const texts: [string, string][] = [];
  DEMO_ANSWERS.forEach((d, i) => texts.push([`demo-${i + 1}-en`, d.en], [`demo-${i + 1}-vi`, d.vi]));
  for (const key of ['nonBaTam', 'aoTuThan'])
    for (const lang of ['en', 'vi']) texts.push([`acc-${key}-${lang}`, await accessoryText(key, lang)]);

  fs.mkdirSync(AUDIO_DIR, { recursive: true });
  for (const f of fs.readdirSync(AUDIO_DIR)) if (f.endsWith('.mp3')) fs.unlinkSync(path.join(AUDIO_DIR, f));

  const table: [string, string][] = [];
  let chars = 0;
  for (const [name, text] of texts) {
    const chunks = speechChunks(text);
    for (let i = 0; i < chunks.length; i++) {
      const chunk = chunks[i];
      if (table.some(([k]) => k === chunk)) continue; // đoạn trùng (vd "[SMILE]") chỉ cần 1 file
      const res = await fetch(`${API}/chat/tts`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Cookie: cookie },
        body: JSON.stringify({ text: chunk }),
      });
      if (res.status === 204) { table.push([chunk, '']); continue; } // không có gì để đọc
      if (!res.ok) fail(`TTS "${chunk.slice(0, 40)}…": ${res.status} ${await res.text()}`);
      const file = `${name}-${String(i + 1).padStart(2, '0')}.mp3`;
      fs.writeFileSync(path.join(AUDIO_DIR, file), Buffer.from(await res.arrayBuffer()));
      table.push([chunk, `/audio/tts/${file}`]);
      chars += chunk.length;
      console.log(`  ${file}`);
    }
  }

  table.sort((a, b) => a[1].localeCompare(b[1]) || a[0].localeCompare(b[0]));
  const lines = table.map(([k, v]) => `  ${JSON.stringify(k)}: ${JSON.stringify(v)},`);
  fs.writeFileSync(TABLE, [
    '// FILE SINH TỰ ĐỘNG bởi scripts/gen-static-tts.ts — chạy lại script khi đổi câu demo, nội dung chấm vàng hoặc giọng.',
    '// Khoá = đoạn câu (speechChunks) ⇒ đường dẫn MP3 làm sẵn; "" = đoạn không có gì để đọc (vd chỉ có thẻ [SMILE]).',
    'export const STATIC_SPEECH: Record<string, string> = {',
    ...lines,
    '};',
    '',
  ].join('\n'));
  console.log(`Xong: ${table.length} đoạn, ~${chars} ký tự TTS ⇒ ${path.relative(ROOT, TABLE)}`);
}

void main();
