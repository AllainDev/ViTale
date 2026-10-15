import fs from 'fs';
import path from 'path';
import { STATIC_SPEECH } from '../staticSpeech';
import { DEMO_ANSWERS } from '../demoChat';
import { speechChunks } from '../../lib/speechChunks';

// V4-07: khách nghe câu demo bằng MP3 làm sẵn ⇒ mọi đoạn của 6 câu demo phải có trong bảng (sinh bởi scripts/gen-static-tts.ts).
describe('STATIC_SPEECH', () => {
  const chunks = DEMO_ANSWERS.flatMap((d) => [...speechChunks(d.en), ...speechChunks(d.vi)]);

  it.each(chunks)('có đoạn demo: %s', (chunk) => {
    expect(Object.prototype.hasOwnProperty.call(STATIC_SPEECH, chunk)).toBe(true);
  });

  it('mọi file MP3 trong bảng tồn tại trong public/', () => {
    const missing = Object.values(STATIC_SPEECH)
      .filter((p) => p && !fs.existsSync(path.join(process.cwd(), 'public', p)));
    expect(missing).toEqual([]);
  });
});
