/** @jest-environment node */
import crypto from 'crypto';
import fs from 'fs';
import path from 'path';
import { JOURNEY_SPEECH } from '../../content/journeySpeech';
import { ELEMENTS, pick, speechKey, TOURS, type Element, type Localized } from '../journey';

const PUBLIC = path.resolve(__dirname, '../../../public');
const sha = (text: string) => crypto.createHash('sha1').update(text).digest('hex').slice(0, 10);

// Thiếu khoá / hash lệch ⇒ chạy lại scripts/gen-journey-tts.ts (docs/HUONG-DAN-TTS-HANH-TRINH.md).
describe('JOURNEY_SPEECH', () => {
  it('mọi tour published có đủ 12 câu/điểm, khớp chữ trong JSON, MP3 tồn tại', () => {
    for (const tour of TOURS)
      for (const stop of tour.stops)
        for (const lang of ['en', 'vi'] as const) {
          const lines: ['intro' | Element, Localized][] = [['intro', stop.tamStory], ...stop.senses.map((s): [Element, Localized] => [s.element, s.tam])];
          expect(lines.map(([k]) => k)).toEqual(['intro', ...ELEMENTS]);
          for (const [key, text] of lines) {
            const id = speechKey(tour.slug, stop.slug, key, lang);
            const clip = JOURNEY_SPEECH[id];
            expect({ id, hash: clip?.hash }).toEqual({ id, hash: sha(pick(text, lang).trim()) });
            expect({ id, exists: !!clip.url && fs.existsSync(path.join(PUBLIC, clip.url)) }).toEqual({ id, exists: true });
          }
        }
  });
});
