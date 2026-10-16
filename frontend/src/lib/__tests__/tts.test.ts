import { feedSpeech, revealLimit, sentenceCut, setSpeechEnabled, stopSpeech } from '../tts';

describe('sentenceCut', () => {
  it('chưa đủ câu dài ⇒ chờ', () => {
    expect(sentenceCut('Ừ. Hồ Gươm', false)).toBe(0);
  });
  it('cắt ở dấu kết câu đầu tiên sau 40 ký tự', () => {
    const s = 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi. Sáng sớm';
    expect(s.slice(0, sentenceCut(s, false))).toBe('Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi.');
  });
  it('xong stream ⇒ đọc hết phần còn lại', () => {
    expect(sentenceCut('Hết', true)).toBe(3);
  });
});

describe('feedSpeech', () => {
  const bodies: string[] = [];
  beforeEach(() => {
    bodies.length = 0;
    global.fetch = jest.fn(async (_url, init) => {
      bodies.push(JSON.parse(String((init as RequestInit).body)).text);
      return { ok: true, blob: async () => new Blob() } as Response;
    }) as unknown as typeof fetch;
    global.URL.createObjectURL = jest.fn(() => 'blob:x');
    global.URL.revokeObjectURL = jest.fn();
    setSpeechEnabled(true);
  });
  afterEach(() => stopSpeech());

  it('chữ stream tới đâu đọc tới câu đó, mỗi câu đúng 1 lần', () => {
    const a = 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi. ';
    const b = 'Sáng sớm người ta đi bộ quanh hồ và uống trà đá.';
    feedSpeech('m1', a, false);
    feedSpeech('m1', a + 'Sáng', false);
    feedSpeech('m1', a + b, true);
    feedSpeech('m1', a + b, true);
    expect(bodies).toEqual([a.trim(), b]);
  });

  it('đoạn đầu cắt sớm (≥40), đoạn sau gom câu tới ≥120 ký tự ⇒ ít request', () => {
    const a = 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi. ';
    const b = 'Sáng sớm người ta đi bộ quanh hồ. ';
    const c = 'Tháp Rùa đứng giữa hồ từ thế kỷ 19. ';
    const d = 'Cầu Thê Húc đỏ rực dẫn vào đền Ngọc Sơn trên đảo Ngọc. Tối';
    feedSpeech('m6', a + b + c + d, false);
    expect(bodies).toEqual([a.trim(), (b + c + 'Cầu Thê Húc đỏ rực dẫn vào đền Ngọc Sơn trên đảo Ngọc.').trim()]);
  });

  it('đoạn chỉ có thẻ hành động / dòng bản đồ ⇒ không gọi TTS', () => {
    const a = 'Ghé Bún chả Hương Liên ở 24 Lê Văn Hưu nhé! ';
    feedSpeech('m5', a, false);
    // corrected_content cuối stream gắn thêm thẻ + dòng bản đồ ⇒ phần đuôi mới không có gì để đọc
    feedSpeech('m5', a + '[SMILE]\n\n📍 Bản đồ: [Bún chả Hương Liên](https://maps.example)', true);
    expect(bodies).toEqual([a.trim()]);
  });

  it('chữ chờ giọng: chưa đọc câu nào ⇒ ghìm ở 0; câu trả lời khác hoặc đã dừng ⇒ không ghìm', () => {
    feedSpeech('m2', 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi. Sáng sớm', false);
    expect(revealLimit('m2')).toBe(0);
    expect(revealLimit('khac')).toBeNull();
    stopSpeech();
    expect(revealLimit('m2')).toBeNull();
  });

  it('rời màn chat ⇒ không đọc; câu đã bị dừng thì không đọc lại từ đầu', () => {
    const a = 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi. ';
    feedSpeech('m3', a, false);
    setSpeechEnabled(false);
    feedSpeech('m3', a + 'Sáng sớm người ta đi bộ quanh hồ.', true);
    feedSpeech('m4', a, true);
    setSpeechEnabled(true);
    feedSpeech('m3', a + 'Sáng sớm người ta đi bộ quanh hồ.', true);
    expect(bodies).toEqual([a.trim()]);
    expect(revealLimit('m3')).toBeNull();
  });
});
