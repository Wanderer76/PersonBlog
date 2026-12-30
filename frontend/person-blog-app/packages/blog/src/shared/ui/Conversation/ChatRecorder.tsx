import { useEffect, useRef, useState } from 'react';
import { Button } from '../Button/Button';
import { Alert } from '../Feedback/Feedback';
import { VoiceMessage, VideoNote, type ChatRecording, type RecordingKind } from './MediaMessage';
import { formatTime } from './formatTime';
import styles from './MediaMessage.module.css';

interface ChatRecorderProps {
  kind: RecordingKind;
  onCancel: () => void;
  onSend: (recording: ChatRecording) => Promise<void> | void;
}

function captureError(reason: unknown) {
  switch ((reason as DOMException)?.name) {
    case 'NotAllowedError': return 'Разрешите доступ к устройствам записи в настройках сайта.';
    case 'NotFoundError': return 'Подключите микрофон и проверьте наличие камеры для видеозаписи.';
    case 'NotReadableError': return 'Устройство занято. Закройте другие приложения записи и попробуйте снова.';
    default: return 'Не удалось записать сообщение. Проверьте подключение устройств.';
  }
}

export function ChatRecorder({ kind, onCancel, onSend }: ChatRecorderProps) {
  const circle = kind === 'circle';
  const limit = circle ? 60 : 300;
  const camera = useRef<HTMLVideoElement>(null);
  const recorder = useRef<MediaRecorder | null>(null);
  const [seconds, setSeconds] = useState(0);
  const [phase, setPhase] = useState<'request' | 'recording' | 'stopping' | 'preview' | 'error'>('request');
  const [recording, setRecording] = useState<ChatRecording>();
  const [error, setError] = useState('');
  const [sending, setSending] = useState(false);

  useEffect(() => {
    let disposed = false;
    let stream: MediaStream | undefined;
    let ticker: number | undefined;
    let timeout: number | undefined;
    const video = camera.current;

    function release() {
      window.clearInterval(ticker);
      window.clearTimeout(timeout);
      if (video) video.srcObject = null;
      stream?.getTracks().forEach(track => { track.onended = null; track.stop(); });
      recorder.current = null;
    }

    function fail(message: string) {
      release();
      if (disposed) return;
      setError(message);
      setPhase('error');
    }

    async function start() {
      if (!navigator.mediaDevices?.getUserMedia || typeof MediaRecorder === 'undefined') {
        fail('Запись недоступна. Проверьте поддержку записи в браузере и подключение по HTTPS или localhost.');
        return;
      }
      try {
        stream = await navigator.mediaDevices.getUserMedia({
          audio: true,
          video: circle && { facingMode: 'user', width: 480, height: 480, aspectRatio: 1 },
        });
        if (disposed) { release(); return; }
        if (video) video.srcObject = stream;
        const device = new MediaRecorder(stream);
        recorder.current = device;
        const chunks: Blob[] = [];
        device.ondataavailable = event => { if (event.data.size) chunks.push(event.data); };
        device.onerror = () => fail('Запись прервалась. Проверьте устройство и повторите попытку.');
        device.onstop = () => {
          if (disposed || recorder.current !== device) return;
          if (!chunks.length) {
            fail('Запись пустая. Попробуйте ещё раз.');
            return;
          }
          release();
          const type = chunks[0].type || device.mimeType;
          const ext = type.includes('mp4') ? (circle ? 'mp4' : 'm4a') : type.includes('ogg') ? 'ogg' : 'webm';
          const file = new File(chunks, kind + '-' + Date.now() + '.' + ext, { type });
          const duration = Math.min(limit, (performance.now() - started) / 1000);
          setRecording({ kind, file, duration });
          setPhase('preview');
        };
        stream.getTracks().forEach(track => {
          track.onended = () => fail('Устройство отключено. Запишите сообщение заново.');
        });
        const started = performance.now();
        device.start();
        setPhase('recording');
        ticker = window.setInterval(() => setSeconds((performance.now() - started) / 1000), 250);
        timeout = window.setTimeout(() => {
          if (device.state === 'recording') {
            setPhase('stopping');
            device.stop();
          }
        }, limit * 1000);
      } catch (reason) {
        fail(captureError(reason));
      }
    }

    void start();
    return () => {
      disposed = true;
      if (recorder.current?.state === 'recording') recorder.current.stop();
      release();
    };
  }, [circle, kind, limit]);

  async function send() {
    if (!recording || sending) return;
    setSending(true);
    setError('');
    try {
      await onSend(recording);
      onCancel();
    } catch {
      setError('Не удалось отправить запись. Попробуйте ещё раз.');
    } finally {
      setSending(false);
    }
  }

  return (
    <div className={styles.recorder}>
      {circle && phase !== 'preview' && phase !== 'error' && (
        <div className={styles.circle}>
          <video autoPlay muted playsInline ref={camera} aria-label="Предпросмотр камеры" className={styles.camera} />
        </div>
      )}
      {phase === 'stopping' && <span role="status">Подготовка записи…</span>}
      {phase === 'request' && <span role="status">Ожидаем доступ к {circle ? 'камере и микрофону' : 'микрофону'}…</span>}
      {phase === 'recording' && (
        <div className={styles.counter}>
          <strong>{circle ? 'Видеокружок' : 'Голосовое сообщение'}</strong>
          <span>{formatTime(Math.min(seconds, limit))} / {formatTime(limit)}</span>
        </div>
      )}
      {phase === 'preview' && recording && (circle
        ? <VideoNote src={recording.file} duration={recording.duration} />
        : <VoiceMessage src={recording.file} duration={recording.duration} />)}
      {error && <Alert>{error}</Alert>}
      <div className={styles.actions}>
        <Button type="button" variant="secondary" disabled={sending} onClick={onCancel}>Отмена</Button>
        {phase === 'recording' && (
          <Button type="button" variant="danger" onClick={() => {
            if (recorder.current?.state !== 'recording') return;
            setPhase('stopping');
            recorder.current.stop();
          }}>Остановить</Button>
        )}
        {recording && <Button type="button" loading={sending} onClick={() => void send()}>Отправить</Button>}
      </div>
    </div>
  );
}
