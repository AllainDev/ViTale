/**
 * Sinh MP3 giọng Tấm (MiniMax, qua backend /chat/tts) cho trang Hành trình + bảng src/content/journeySpeech.ts.
 * Đặc tả: docs/HUONG-DAN-TTS-HANH-TRINH.md. Mỗi điểm 12 câu: intro + 5 giác quan, × en/vi.
 * Chạy trong frontend/ (PowerShell):
 *   $env:TTS_GEN_EMAIL="<email tài khoản production>"; $env:TTS_GEN_PASSWORD="<mật khẩu>"; npx --yes tsx scripts/gen-journey-tts.ts --dry-run
 *   $env:TTS_GEN_EMAIL="<email tài khoản production>"; $env:TTS_GEN_PASSWORD="<mật khẩu>"; npx --yes tsx scripts/gen-journey-tts.ts
 * Tuỳ chọn: --tour <slug> (chỉ một tour), --dry-run (chỉ in danh sách + tổng ký tự), TTS_GEN_API (mặc định https://vitale.com.vn/api/v1 — gọi thẳng api.vitale.com.vn bị 403 PROXY_REQUIRED).
 * File đã có và câu không đổi (hash khớp) ⇒ bỏ qua, không tốn ký tự. Câu không còn trong JSON ⇒ xoá MP3.
 */
import crypto from 'crypto';
import fs from 'fs';
import path from 'path';
import { JOURNEY_SPEECH, type JourneyClip } from '../src/content/journeySpeech';

const API = (process.env.TTS_GEN_API || 'https://vitale.com.vn/api/v1').replace(/\/$/, '');
const ROOT = path.resolve(__dirname, '..');
const CONTENT_DIR = path.join(ROOT, 'src', 'content', 'journey');
const AUDIO_DIR = path.join(ROOT, 'public', 'audio', 'journey');
const TABLE = path.join(ROOT, 'src', 'content', 'journeySpeech.ts');
const LANGS = ['en', 'vi'] as const;

const args = process.argv.slice(2);
const DRY = args.includes('--dry-run');
const ONLY_TOUR = args.includes('--tour') ? args[args.indexOf('--tour') + 1] : undefined;

type L = { en: string; vi: string };
interface TourJson { slug: string; published: boolean; stops: { slug: string; tamStory: L; senses?: { element: string; tam: L }[] }[] }
interface Item { id: string; tour: string; file: string; text: string; hash: string; lang: string }

function fail(msg: string): never {
  console.error(`LỖI: ${msg}`);
  process.exit(1);
}

const sha = (text: string) => crypto.createHash('sha1').update(text).digest('hex').slice(0, 10);

function collect(): { items: Item[]; tours: string[] } {
  const items: Item[] = [];
  const tours: string[] = [];
  for (const f of fs.readdirSync(CONTENT_DIR).filter((f) => f.endsWith('.json')).sort()) {
    const tour = JSON.parse(fs.readFileSync(path.join(CONTENT_DIR, f), 'utf8')) as TourJson;
    if (!tour.published || (ONLY_TOUR && tour.slug !== ONLY_TOUR)) continue;
    tours.push(tour.slug);
    for (const stop of tour.stops) {
      if (!stop.senses?.length) fail(`${tour.slug}/${stop.slug} chưa có senses[] — báo lại chủ dự án, không tự viết câu`);
      const lines: [string, L][] = [['intro', stop.tamStory], ...stop.senses.map((s): [string, L] => [s.element, s.tam])];
      for (const [key, text] of lines)
        for (const lang of LANGS) {
          const t = text[lang]?.trim();
          if (!t) fail(`${tour.slug}/${stop.slug}/${key}/${lang} rỗng`);
          items.push({ id: `${tour.slug}/${stop.slug}/${key}/${lang}`, tour: tour.slug, file: `${stop.slug}-${key}-${lang}.mp3`, text: t, hash: sha(t), lang });
        }
    }
  }
  if (ONLY_TOUR && !tours.length) fail(`không có tour published "${ONLY_TOUR}"`);
  return { items, tours };
}

const fileOf = (it: Item) => path.join(AUDIO_DIR, it.tour, it.file);
const urlOf = (it: Item) => `/audio/journey/${it.tour}/${it.file}`;

/** Đã có và câu không đổi ⇒ không cần gọi API. url "" = server trả 204 (không có gì để đọc). */
function upToDate(it: Item): boolean {
  const old = JOURNEY_SPEECH[it.id];
  if (!old || old.hash !== it.hash) return false;
  return old.url === '' || (old.url === urlOf(it) && fs.existsSync(fileOf(it)) && fs.statSync(fileOf(it)).size > 0);
}

function writeTable(table: Record<string, JourneyClip>) {
  const lines = Object.keys(table).sort().map((k) => `  ${JSON.stringify(k)}: ${JSON.stringify(table[k])},`);
  fs.writeFileSync(TABLE, [
    '// FILE SINH TỰ ĐỘNG bởi scripts/gen-journey-tts.ts — chạy lại khi đổi câu Tấm kể (docs/HUONG-DAN-TTS-HANH-TRINH.md).',
    'export interface JourneyClip { url: string; text: string; hash: string }',
    '/** Khoá: `${tour}/${stop}/${key}/${lang}` (xem speechKey trong lib/journey.ts). */',
    'export const JOURNEY_SPEECH: Record<string, JourneyClip> = {',
    ...lines,
    '};',
    '',
  ].join('\n'));
}

async function login(): Promise<string> {
  const email = process.env.TTS_GEN_EMAIL;
  const password = process.env.TTS_GEN_PASSWORD;
  if (!email || !password) fail('thiếu TTS_GEN_EMAIL / TTS_GEN_PASSWORD');
  const res = await fetch(`${API}/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  });
  if (!res.ok) fail(`đăng nhập ${res.status}: ${await res.text()}`);
  const jwt = res.headers.getSetCookie().find((c) => c.startsWith('vitale_jwt='));
  if (!jwt) fail('đăng nhập không trả cookie vitale_jwt');
  return jwt.split(';')[0];
}

async function main() {
  const { items, tours } = collect();
  const todo = items.filter((it) => !upToDate(it));
  for (const it of items) console.log(`  ${todo.includes(it) ? 'MỚI' : 'có '} ${it.id} (${it.text.length})`);
  const chars = (list: Item[]) => list.reduce((n, it) => n + it.text.length, 0);
  console.log(`${items.length} câu, ${chars(items)} ký tự · cần sinh ${todo.length} câu, ${chars(todo)} ký tự TTS (trần 20.000/ngày/tài khoản).`);
  if (DRY) return;

  // Bảng mới: tour khác (khi --tour) giữ nguyên; tour đang chạy chỉ còn câu đang có trong JSON.
  const table: Record<string, JourneyClip> = {};
  for (const [k, v] of Object.entries(JOURNEY_SPEECH)) if (ONLY_TOUR && !k.startsWith(`${ONLY_TOUR}/`)) table[k] = v;
  for (const it of items) if (!todo.includes(it)) table[it.id] = JOURNEY_SPEECH[it.id];

  // Xoá MP3 không còn câu tương ứng (chỉ trong các tour đang xử lý; chạy đủ ⇒ cả thư mục tour đã gỡ).
  const wanted = new Set(items.map(fileOf));
  const dirs = ONLY_TOUR ? tours : fs.existsSync(AUDIO_DIR) ? fs.readdirSync(AUDIO_DIR) : [];
  for (const d of dirs) {
    const dir = path.join(AUDIO_DIR, d);
    if (!fs.existsSync(dir)) continue;
    for (const f of fs.readdirSync(dir)) {
      const p = path.join(dir, f);
      if (f.endsWith('.mp3') && !wanted.has(p)) { fs.unlinkSync(p); console.log(`  xoá ${d}/${f}`); }
    }
  }

  if (todo.length === 0) { writeTable(table); console.log('Không có câu mới — không gọi API.'); return; }
  const cookie = await login();
  let done = 0;
  try {
    for (const it of todo) {
      const res = await fetch(`${API}/chat/tts`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Cookie: cookie },
        body: JSON.stringify({ text: it.text, language: it.lang }),
      });
      if (res.status === 429) {
        const body = await res.text();
        if (body.includes('TTS_BUDGET_EXHAUSTED')) { console.error(`Hết trần TTS hôm nay: còn thiếu ${todo.length - done} câu — chạy lại ngày mai.`); process.exitCode = 1; return; }
        throw new Error(`TTS ${it.id}: 429 ${body}`);
      }
      if (res.status === 204) { table[it.id] = { url: '', text: it.text, hash: it.hash }; done++; continue; }
      if (!res.ok) throw new Error(`TTS ${it.id}: ${res.status} ${await res.text()}`);
      fs.mkdirSync(path.dirname(fileOf(it)), { recursive: true });
      fs.writeFileSync(fileOf(it), Buffer.from(await res.arrayBuffer()));
      table[it.id] = { url: urlOf(it), text: it.text, hash: it.hash };
      done++;
      console.log(`  ${it.tour}/${it.file}`);
    }
    console.log(`Xong: sinh ${done} câu ⇒ ${path.relative(ROOT, TABLE)}`);
  } finally {
    writeTable(table); // ghi cả khi dừng giữa chừng ⇒ lần sau không sinh lại câu đã có
  }
}

main().catch((e: Error) => { console.error(`LỖI: ${e.message}`); process.exitCode = 1; });
