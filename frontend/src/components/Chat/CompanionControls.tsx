'use client';
import { tr } from '../../lib/i18n';
import { useState, useRef, useEffect } from 'react';
import { Mic, MicOff, Camera, Share2 } from 'lucide-react';
import { useChat } from '@/context/ChatContext';
import { captureScreenshot } from './captureScreenshot';
import { pathFor } from '../../lib/routes';

interface CompanionControlsProps {
  onTranscript: (text: string) => void;
  targetRef: React.RefObject<HTMLElement | null>;
}

// Type for browser SpeechRecognition (not in TS stdlib yet)
/** Phần tối thiểu của SpeechRecognitionEvent mà component dùng (Web Speech API chưa có trong lib.dom). */
type SpeechRecognitionResultEvent = {
  results: ArrayLike<ArrayLike<{ transcript: string }>>;
};

type SpeechRecognitionInstance = {
  start: () => void;
  stop: () => void;
  abort: () => void;
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onresult: ((event: SpeechRecognitionResultEvent) => void) | null;
  onend: (() => void) | null;
  onerror: ((event: Event) => void) | null;
};

declare global {
  interface Window {
    SpeechRecognition?: new () => SpeechRecognitionInstance;
    webkitSpeechRecognition?: new () => SpeechRecognitionInstance;
  }
}

export function CompanionControls({ onTranscript, targetRef }: CompanionControlsProps) {
  const { language } = useChat();
  const [isListening, setIsListening] = useState(false);
  const [sttSupported, setSttSupported] = useState(true);
  const recognitionRef = useRef<SpeechRecognitionInstance | null>(null);

  useEffect(() => {
    const SR = window.SpeechRecognition ?? window.webkitSpeechRecognition;
    if (!SR) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- phát hiện Web Speech API — chỉ có trên trình duyệt
      setSttSupported(false);
      return;
    }
    const recognition = new SR();
    recognition.lang = language === 'vi' ? 'vi-VN' : 'en-US';
    recognition.continuous = false;
    recognition.interimResults = false;
    recognition.onresult = (event) => {
      const transcript = event.results[0][0].transcript;
      onTranscript(transcript);
      setIsListening(false);
    };
    recognition.onend = () => setIsListening(false);
    recognition.onerror = () => setIsListening(false);
    recognitionRef.current = recognition;
  }, [language, onTranscript]);

  const toggleVoice = () => {
    if (!recognitionRef.current) return;
    if (isListening) {
      recognitionRef.current.stop();
      setIsListening(false);
    } else {
      recognitionRef.current.start();
      setIsListening(true);
    }
  };

  const handleCamera = async () => {
    if (!targetRef.current) return;
    try {
      await captureScreenshot(targetRef.current);
    } catch (err) {
      console.error('[CompanionControls] screenshot failed', err);
    }
  };

  const handleShare = async () => {
    const shareData = {
      title: 'ViTale',
      text: tr(language).chat.talkWithMai,
      url: typeof window !== 'undefined'
        ? `${window.location.origin}${pathFor(language, 'assistant')}`
        : pathFor(language, 'assistant'),
    };
    if (typeof navigator !== 'undefined' && 'share' in navigator) {
      try {
        await navigator.share(shareData);
        return;
      } catch {
        // fallthrough to clipboard
      }
    }
    if (typeof navigator !== 'undefined' && navigator.clipboard) {
      await navigator.clipboard.writeText(shareData.url);
      console.info('[CompanionControls] link copied to clipboard');
    }
  };

  const labels = {
    voice: tr(language).chat.enableVoice,
    camera: tr(language).chat.screenshot,
    share: tr(language).chat.share,
  };

  const buttonBase = 'w-11 h-11 rounded-full flex items-center justify-center ' +
                     'bg-white/85 dark:bg-white/10 backdrop-blur ' +
                     'border border-hong-phan/80 dark:border-white/15 ' +
                     'text-chu-phu dark:text-kem/80 ' +
                     'hover:text-hong-sen hover:border-hong-sen/60 hover:-translate-y-0.5 ' +
                     'dark:hover:text-hong-phan ' +
                     'transition-all active:scale-95 touch-manipulation shadow-sm ' +
                     'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50';

  return (
    <div className="flex flex-col items-center gap-3 z-25">
      {sttSupported && (
        <button
          onClick={toggleVoice}
          aria-label={labels.voice}
          aria-pressed={isListening}
          data-testid="voice-button"
          className={buttonBase + (isListening
            ? ' ring-2 ring-do-son text-do-son animate-pulse'
            : '')}
        >
          {isListening
            ? <MicOff className="w-5 h-5" />
            : <Mic className="w-5 h-5" />}
        </button>
      )}
      <button
        onClick={handleCamera}
        aria-label={labels.camera}
        data-testid="camera-button"
        className={buttonBase}
      >
        <Camera className="w-5 h-5" />
      </button>
      <button
        onClick={handleShare}
        aria-label={labels.share}
        data-testid="share-button"
        className={buttonBase}
      >
        <Share2 className="w-5 h-5" />
      </button>
    </div>
  );
}