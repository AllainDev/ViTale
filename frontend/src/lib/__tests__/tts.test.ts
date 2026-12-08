import { feedSpeech, isSpeechBusy, isSpeechPlaying, isVoiceBudgetExhausted, isVoiceMuted, playSpeechUrl, sentenceCut, setSpeechEnabled, setVoiceMuted, stopSpeech } from '../tts';
import { speechChunks } from '../speechChunks';
import { DEMO_ANSWERS } from '../../content/demoChat';

// V4-07: bảng MP3 tĩnh để trống (mỗi test tự thêm khoá cần) ⇒ đoạn nào cũng đi qua fetch để ghi lại.
const mockStatic: Record<string, string> = {};
jest.mock('../../content/staticSpeech', () => ({ get STATIC_SPEECH() { return mockStatic; } }));

const flush = () => new Promise((r) => setTimeout(r, 0));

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

  it('không đọc dòng 📍 bản đồ và 🍽 ảnh món server gắn cuối', () => {
    const a = 'Bún chả Hương Liên ở 24 Lê Văn Hưu, gần hồ, mở cửa tới 20 giờ.';
    const full = a + '\n📍 Bản đồ: [Bún chả Hương Liên](https://maps.example)\n🍽 ![bún chả](/dishes/bun-cha.webp "bún chả — Ảnh: X, CC BY-SA 4.0")';
    feedSpeech('p1', a + '\n📍 Bản', false);
    feedSpeech('p1', full, true);
    expect(bodies).toEqual([a]);
  });

  it('đọc theo ngôn ngữ câu trả lời (hỏi tiếng Anh trên trang tiếng Việt ⇒ giọng tiếng Anh)', () => {
    feedSpeech('l1', 'Try Bún chả Hương Liên at 24 Lê Văn Hưu, near the lake.', true, 'en');
    const init = (global.fetch as jest.Mock).mock.calls[0][1] as RequestInit;
    expect(JSON.parse(String(init.body)).language).toBe('en');
  });

  it('đang đọc ⇒ bận; dừng ⇒ hết bận', () => {
    feedSpeech('m2', 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi. Sáng sớm', false);
    expect(isSpeechBusy()).toBe(true);
    stopSpeech();
    expect(isSpeechBusy()).toBe(false);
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
    expect(isSpeechBusy()).toBe(false);
  });

  it('tắt giọng ⇒ dừng câu đang đọc, không gọi TTS; nhớ lựa chọn; bật lại ⇒ câu sau đọc', async () => {
    const a = 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi. ';
    feedSpeech('mu1', a, false);
    expect(isSpeechBusy()).toBe(true);
    setVoiceMuted(true);
    expect(isVoiceMuted()).toBe(true);
    expect(window.localStorage.getItem('vitale.voiceMuted')).toBe('1');
    expect(isSpeechBusy()).toBe(false);
    feedSpeech('mu2', a, true);
    expect(isSpeechBusy()).toBe(false);
    await expect(playSpeechUrl('greeting', '/audio/x.mp3')).resolves.toBe(true);
    expect(bodies).toEqual([a.trim()]);
    // Tấm kể (Hành trình) có cờ tắt tiếng riêng ⇒ tắt giọng chatbot không chặn clip của nó.
    const play = jest.spyOn(HTMLMediaElement.prototype, 'play').mockResolvedValue(undefined);
    await expect(playSpeechUrl('north-spring/van-mieu/intro/vi', '/audio/j.mp3', true)).resolves.toBe(true);
    expect(play).toHaveBeenCalledTimes(1);
    expect(isSpeechPlaying('north-spring/van-mieu/intro/vi')).toBe(true);
    expect(isSpeechPlaying('greeting')).toBe(false);
    play.mockRestore();
    stopSpeech();
    setVoiceMuted(false);
    expect(window.localStorage.getItem('vitale.voiceMuted')).toBe('0');
    feedSpeech('mu3', a, true);
    expect(bodies).toEqual([a.trim(), a.trim()]);
  });

  // V4-07: đoạn gửi đi không phụ thuộc tốc độ chữ đến ⇒ khớp bảng MP3 tĩnh do script sinh bằng speechChunks.
  const demoTexts = DEMO_ANSWERS.flatMap((d, i) => [[`demo-${i + 1}-en`, d.en], [`demo-${i + 1}-vi`, d.vi]]);
  it.each(demoTexts)('%s: từng ký tự / từng khối 3 ký tự / cả câu 1 lần ⇒ cùng các đoạn như speechChunks', (name, text) => {
    const expected = speechChunks(text);

    for (let i = 1; i < text.length; i++) feedSpeech(`${name}-c`, text.slice(0, i), false);
    feedSpeech(`${name}-c`, text, true);
    expect(bodies).toEqual(expected);

    bodies.length = 0;
    for (let i = 3; i < text.length; i += 3) feedSpeech(`${name}-3`, text.slice(0, i), false);
    feedSpeech(`${name}-3`, text, true);
    expect(bodies).toEqual(expected);

    bodies.length = 0;
    feedSpeech(`${name}-all`, text, true);
    expect(bodies).toEqual(expected);
  });

  it('đoạn có trong bảng MP3 tĩnh ⇒ không gọi API (kể cả đoạn "" không có gì để đọc)', () => {
    mockStatic['Nón ba tầm là chiếc nón rộng vành của phụ nữ Bắc Bộ xưa.'] = '/audio/tts/acc-nonBaTam-vi-01.mp3';
    mockStatic['[SMILE]'] = '';
    feedSpeech('s1', 'Nón ba tầm là chiếc nón rộng vành của phụ nữ Bắc Bộ xưa. [SMILE]', true);
    expect(global.fetch).not.toHaveBeenCalled();
    delete mockStatic['Nón ba tầm là chiếc nón rộng vành của phụ nữ Bắc Bộ xưa.'];
    delete mockStatic['[SMILE]'];
  });

  // FINDINGS V4-005: Safari chỉ cho phát trên phần tử đã play() trong cú chạm ⇒ chạm đầu tiên mở khoá, giọng đọc dùng lại đúng phần tử đó.
  it('cú chạm đầu tiên mở khoá audio; câu đọc sau đó phát trên CHÍNH phần tử đã mở khoá', async () => {
    const played: { el: HTMLMediaElement; src: string }[] = [];
    const spy = jest.spyOn(HTMLMediaElement.prototype, 'play').mockImplementation(function (this: HTMLMediaElement) {
      played.push({ el: this, src: this.getAttribute('src') ?? '' });
      return Promise.resolve();
    });
    jest.spyOn(HTMLMediaElement.prototype, 'pause').mockImplementation(() => {});

    window.dispatchEvent(new Event('pointerdown'));
    feedSpeech('u1', 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi.', true);
    await flush(); await flush();

    expect(played[0].src).toMatch(/^data:audio\/wav/);
    expect(played[1]).toEqual({ el: played[0].el, src: 'blob:x' });
    spy.mockRestore();
  });

  it('429 TTS_BUDGET_EXHAUSTED ⇒ câu trả lời đó báo hết lượt giọng đọc', async () => {
    global.fetch = jest.fn(async () => ({
      ok: false,
      status: 429,
      json: async () => ({ errorCode: 'TTS_BUDGET_EXHAUSTED', details: { scope: 'user', resetAt: '2000-01-01T00:00:00Z' } }),
    }) as Response) as unknown as typeof fetch;

    feedSpeech('b1', 'Hồ Gươm nằm giữa lòng Hà Nội, gắn với vua Lê Lợi.', true);
    await flush();

    expect(isVoiceBudgetExhausted('b1')).toBe(true);
    expect(isVoiceBudgetExhausted('khac')).toBe(false);
  });
});
