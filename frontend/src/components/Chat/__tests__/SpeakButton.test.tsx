import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import '@testing-library/jest-dom';
import { SpeakButton } from '../SpeakButton';
import { stopSpeech } from '@/lib/tts';

describe('SpeakButton', () => {
  const play = jest.fn(() => Promise.resolve());
  const pause = jest.fn();
  const fetchMock = jest.fn();

  beforeAll(() => {
    Object.defineProperty(window.HTMLMediaElement.prototype, 'play', { configurable: true, value: play });
    Object.defineProperty(window.HTMLMediaElement.prototype, 'pause', { configurable: true, value: pause });
    URL.createObjectURL = jest.fn(() => 'blob:tts');
    global.fetch = fetchMock as unknown as typeof fetch;
  });

  beforeEach(() => {
    jest.clearAllMocks();
    fetchMock.mockResolvedValue({ ok: true, blob: () => Promise.resolve(new Blob(['mp3'])) });
  });

  afterEach(() => act(() => stopSpeech()));

  it('plays the answer on click and stops on second click', async () => {
    render(<SpeakButton id="m1" text="Xin chào Hà Nội" language="vi" />);
    const btn = screen.getByTestId('speak-button');
    expect(btn).toHaveAccessibleName('Nghe Nàng Tấm đọc');

    fireEvent.click(btn);
    await waitFor(() => expect(btn).toHaveAttribute('aria-pressed', 'true'));
    expect(fetchMock).toHaveBeenCalledWith(expect.stringContaining('/chat/tts'),
      expect.objectContaining({ method: 'POST', body: JSON.stringify({ text: 'Xin chào Hà Nội' }) }));
    expect(play).toHaveBeenCalled();

    fireEvent.click(btn);
    expect(btn).toHaveAttribute('aria-pressed', 'false');
    expect(pause).toHaveBeenCalled();
  });

  it('replays from cache without calling the TTS API again', async () => {
    render(<SpeakButton id="m2" text="Hồ Gươm" language="vi" />);
    const btn = screen.getByTestId('speak-button');
    fireEvent.click(btn);
    await waitFor(() => expect(btn).toHaveAttribute('aria-pressed', 'true'));
    fireEvent.click(btn);
    fireEvent.click(btn);
    await waitFor(() => expect(btn).toHaveAttribute('aria-pressed', 'true'));
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it('only one answer plays at a time', async () => {
    render(<>
      <SpeakButton id="a" text="Một" language="en" />
      <SpeakButton id="b" text="Hai" language="en" />
    </>);
    const [a, b] = screen.getAllByTestId('speak-button');
    fireEvent.click(a);
    await waitFor(() => expect(a).toHaveAttribute('aria-pressed', 'true'));
    fireEvent.click(b);
    await waitFor(() => expect(b).toHaveAttribute('aria-pressed', 'true'));
    expect(a).toHaveAttribute('aria-pressed', 'false');
    expect(a).toHaveAccessibleName('Listen');
  });

  it('shows a retry state when the TTS request fails', async () => {
    fetchMock.mockResolvedValueOnce({ ok: false, status: 503 });
    jest.spyOn(console, 'warn').mockImplementation(() => {});
    render(<SpeakButton id="m3" text="Lỗi" language="vi" />);
    fireEvent.click(screen.getByTestId('speak-button'));
    await waitFor(() => expect(screen.getByTestId('speak-button'))
      .toHaveAccessibleName('Chưa đọc được — bấm để thử lại'));
  });
});
