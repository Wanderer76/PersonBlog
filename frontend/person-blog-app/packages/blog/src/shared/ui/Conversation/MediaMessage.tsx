import { useEffect, useRef, useState } from 'react';
import { Alert } from '../Feedback/Feedback';
import { formatTime } from './formatTime';
import styles from './MediaMessage.module.css';

export type RecordingKind = 'voice' | 'circle';

export interface ChatRecording {
  kind: RecordingKind;
  file: File;
  /** Длительность в секундах. */
  duration: number;
}

interface PlayerProps {
  src: string | Blob;
  duration?: number;
  label?: string;
}

function MediaPlayer({ src, duration, label, kind }: PlayerProps & { kind: RecordingKind }) {
  const player = useRef<HTMLMediaElement | null>(null);
  const [playing, setPlaying] = useState(false);
  const [position, setPosition] = useState(0);
  const [length, setLength] = useState(duration ?? 0);
  const [error, setError] = useState(false);
  const circle = kind === 'circle';
  const title = label ?? (circle ? 'Видеокружок' : 'Голосовое сообщение');

  useEffect(() => {
    const element = player.current!;
    const url = typeof src === 'string' ? src : URL.createObjectURL(src);
    element.src = url;
    element.load();
    return () => {
      element.pause();
      element.removeAttribute('src');
      element.load();
      if (typeof src !== 'string') URL.revokeObjectURL(url);
    };
  }, [src]);

  async function toggle() {
    const element = player.current!;
    if (!element.paused) {
      element.pause();
      return;
    }
    try {
      if (error) element.load();
      setError(false);
      await element.play();
    } catch (reason) {
      if ((reason as Error).name !== 'AbortError') setError(true);
    }
  }

  const events = {
    preload: 'metadata',
    'aria-label': title,
    onPlay: () => setPlaying(true),
    onPause: () => setPlaying(false),
    onEnded: () => setPlaying(false),
    onEmptied: () => { setPosition(0); setPlaying(false); setLength(duration ?? 0); setError(false); },
    onTimeUpdate: () => setPosition(player.current?.currentTime ?? 0),
    onDurationChange: () => {
      const seconds = player.current?.duration;
      if (seconds && Number.isFinite(seconds)) setLength(seconds);
    },
    onError: () => setError(true),
  } as const;

  const playButton = (
    <button type="button" className={styles.play} data-playing={playing} onClick={() => void toggle()}
      aria-label={(playing ? 'Пауза' : 'Воспроизвести') + ' — ' + title}>
      <span aria-hidden="true">{playing ? 'Ⅱ' : '▶'}</span>
    </button>
  );

  return (
    <div className={styles.player} data-circle={circle}>
      {circle ? (
        <div className={styles.circle}>
          <video {...events} playsInline ref={node => { player.current = node; }} />
          {playButton}
        </div>
      ) : <audio {...events} ref={node => { player.current = node; }} />}
      <div className={styles.controls}>
        {!circle && playButton}
        <input type="range" min={0} max={length || position || 1} step={0.1} value={position}
          aria-label={'Перемотка — ' + title} aria-valuetext={formatTime(position)}
          disabled={!length} onChange={event => {
            player.current!.currentTime = Number(event.target.value);
            setPosition(Number(event.target.value));
          }} />
        <small>{formatTime(playing || position ? position : Math.ceil(length))}</small>
      </div>
      {error && <Alert>Не удалось воспроизвести запись. Попробуйте ещё раз.</Alert>}
    </div>
  );
}

export function VoiceMessage(props: PlayerProps) {
  return <MediaPlayer {...props} kind="voice" />;
}

export function VideoNote(props: PlayerProps) {
  return <MediaPlayer {...props} kind="circle" />;
}
