'use client';
import { useSyncExternalStore } from 'react';
import { Loader2, Square, Volume2, VolumeX } from 'lucide-react';
import { tr } from '@/lib/i18n';
import { speechStateOf, subscribeSpeech, toggleSpeech, type SpeechState } from '@/lib/tts';

const ICONS = { idle: Volume2, loading: Loader2, playing: Square, error: VolumeX };

/** Nút loa dưới câu trả lời của Mai — user chủ động bấm để nghe. */
export function SpeakButton({ id, text, language }: { id: string; text: string; language: string }) {
  const state = useSyncExternalStore<SpeechState>(subscribeSpeech, () => speechStateOf(id), () => 'idle');
  const t = tr(language).chat;
  const label = state === 'idle' ? t.listen : state === 'error' ? t.ttsError : t.stopListening;
  const Icon = ICONS[state];

  return (
    <button
      type="button"
      onClick={() => void toggleSpeech(id, text)}
      aria-label={label}
      title={label}
      aria-pressed={state === 'playing'}
      data-testid="speak-button"
      className="mt-1 -ml-1 inline-flex items-center justify-center w-7 h-7 rounded-full
                 text-hong-sen dark:text-hong-phan hover:bg-hong-phan/30 dark:hover:bg-white/10
                 transition-colors touch-manipulation
                 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50"
    >
      <Icon className={`w-4 h-4${state === 'loading' ? ' animate-spin' : ''}`} aria-hidden="true" />
    </button>
  );
}
