import { act, fireEvent, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { useEffect } from 'react';

// Model 3D "tải xong" ngay khi mount.
jest.mock('next/dynamic', () => () => {
  const Component = ({ onAvatarLoaded }: { onAvatarLoaded?: () => void }) => {
    useEffect(() => { onAvatarLoaded?.(); }, [onAvatarLoaded]);
    return <div data-testid="dynamic-avatar" />;
  };
  return Component;
});

let language = 'vi';
jest.mock('../../../context/ChatContext', () => ({ useChat: () => ({ language }) }));

const playSpeechUrl = jest.fn();
jest.mock('../../../lib/tts', () => ({ playSpeechUrl: (...args: unknown[]) => playSpeechUrl(...args) }));

import { AvatarStage } from '../AvatarStage';

describe('AvatarStage greeting', () => {
  beforeEach(() => {
    jest.useFakeTimers();
    playSpeechUrl.mockReset().mockResolvedValue(true);
    language = 'vi';
  });
  afterEach(() => jest.useRealTimers());

  it('greets with wave text + Vietnamese voice once the model loads', async () => {
    render(<AvatarStage />);
    await act(async () => { jest.advanceTimersByTime(500); });

    expect(screen.getByText('Chào bạn, mình là Nàng Tấm, bạn có cần giúp gì không?')).toBeInTheDocument();
    expect(playSpeechUrl).toHaveBeenCalledWith('greeting', '/audio/greeting-vi.mp3');
  });

  it('uses the English greeting when the UI language is EN', async () => {
    language = 'en';
    render(<AvatarStage />);
    await act(async () => { jest.advanceTimersByTime(500); });

    expect(screen.getByText("Hi, I'm Nàng Tấm! Do you need any help?")).toBeInTheDocument();
    expect(playSpeechUrl).toHaveBeenCalledWith('greeting', '/audio/greeting-en.mp3');
  });

  it('retries the voice on first interaction when autoplay is blocked', async () => {
    playSpeechUrl.mockResolvedValueOnce(false);
    render(<AvatarStage />);
    await act(async () => { jest.advanceTimersByTime(500); });
    expect(playSpeechUrl).toHaveBeenCalledTimes(1);

    fireEvent.pointerDown(window);
    fireEvent.pointerDown(window);
    expect(playSpeechUrl).toHaveBeenCalledTimes(2);
  });

  it('no longer reacts to taps on the avatar', async () => {
    render(<AvatarStage />);
    await act(async () => { jest.advanceTimersByTime(500); });
    expect(screen.queryByRole('button', { name: /chạm|tap/i })).not.toBeInTheDocument();
    expect(screen.queryByText(/đang vẫy tay/)).not.toBeInTheDocument();
  });
});
