import { useRef, useState } from 'react';
import {
  Attachment, Button, ChatHeader, ChatItem, ChatMessage, CommentItem, Composer,
  ChatRecorder, FilePicker, Input, State, TypingIndicator, VideoNote, VoiceMessage,
  type ChatRecording, type RecordingKind,
} from '@/shared/ui';
import styles from './Showcase.module.css';

export function FilesExample() {
  const [files, setFiles] = useState<File[]>([]);
  const [retry, setRetry] = useState(false);
  const [progress, setProgress] = useState(65);

  return (
    <div className={styles.feedback}>
      <FilePicker multiple accept="image/*,video/*,.pdf" maxBytes={20 * 1024 ** 2}
        label="Выберите файлы" hint="Перетащите изображения, видео или PDF до 20 МБ каждый"
        onFiles={selected => setFiles([...files, ...selected])} />
      {files.map((file, index) => (
        <Attachment key={index} name={file.name} size={file.size}
          onRemove={() => setFiles(files.filter((_, i) => i !== index))} />
      ))}
      <h2>Примеры загрузки</h2>
      <Attachment name="Заставка.webp" size={860000}
        preview={<span className={styles.preview} aria-hidden="true" />} />
      <Attachment name="Интервью.mp4" size={16100000} progress={progress} />
      <input type="range" aria-label="Прогресс загрузки" value={progress} onChange={event => setProgress(+event.target.value)} />
      <Attachment name="Сценарий.pdf" size={342000}
        error={retry ? undefined : 'Загрузка прервана'} onRetry={() => setRetry(true)} />
    </div>
  );
}

export function CommentsExample() {
  const [comments, setComments] = useState<string[]>([]);
  const [replies, setReplies] = useState<string[]>([]);
  const [replying, setReplying] = useState(false);
  const [fail, setFail] = useState(false);

  return (
    <div className={styles.feedback}>
      <h2>Комментарии</h2>
      <Composer placeholder="Добавьте комментарий…" onSend={text => {
        if (fail) throw new Error('Пример ошибки');
        setComments([...comments, text]);
      }} />
      <label><input type="checkbox" checked={fail} onChange={event => setFail(event.target.checked)} /> Ошибка отправки</label>
      <CommentItem name="Анна Лебедева" time="Сегодня, 12:35"
        actions={replying ? (
          <Composer placeholder="Ответ Анне" onCancel={() => setReplying(false)}
            onSend={text => { setReplies([...replies, text]); setReplying(false); }} />
        ) : (
          <Button variant="ghost" size="small" onClick={() => setReplying(true)}>Ответить</Button>
        )}
        replies={replies.map((text, index) => <CommentItem key={index} name="Вы" time="Только что">{text}</CommentItem>)}
      >
        В какой программе вы монтировали видео?
      </CommentItem>
      {comments.map((text, index) => <CommentItem key={index} name="Вы" time="Только что">{text}</CommentItem>)}
    </div>
  );
}

interface ExampleMessage {
  text: string;
  time: string;
  files?: File[];
  recording?: ChatRecording;
  own?: boolean;
  status?: 'failed' | 'read' | 'sent';
  reply?: string;
}

interface ExampleChat {
  name: string;
  online?: boolean;
  status?: string;
  unread: number;
  messages: ExampleMessage[];
}

const chats: ExampleChat[] = [
  { name: 'Саша Морозова', online: true, unread: 0, messages: [
    { text: 'Посмотрела черновик. Добавим кадры с набережной?', time: '10:12' },
    { text: 'Да, поставлю их после вступления.', own: true, time: '10:15', status: 'read', reply: 'Добавим кадры с набережной?' },
    { text: 'Как тебе новая обложка?', own: true, time: '10:18', status: 'failed' },
  ] },
  { name: 'Редакция', status: '5 участников', unread: 2, messages: [
    { text: 'Выпуск готов к публикации', time: '09:42' },
    { text: 'Поставим на пятницу?', time: '09:48' },
  ] },
  { name: 'Илья Котов', unread: 0, messages: [{ text: 'Спасибо за подборку!', time: 'Вчера' }] },
];

export function ChatExample() {
  const history = useRef<HTMLDivElement>(null);
  const [active, setActive] = useState(0);
  const [mode, setMode] = useState<RecordingKind | null>(null);
  const [search, setSearch] = useState('');
  const [dialogs, setDialogs] = useState(chats);
  const chat = dialogs[active];

  function preview(message: ExampleMessage) {
    if (message.recording) return message.recording.kind === 'voice' ? 'Голосовое сообщение' : 'Видеокружок';
    return message.text || 'Вложение';
  }

  function update(index: number, messages: ExampleMessage[]) {
    setDialogs(dialogs.map((item, i) => i === index ? { ...item, messages, unread: 0 } : item));
  }

  function send(content: Pick<ExampleMessage, 'text' | 'files' | 'recording'>) {
    update(active, [...chat.messages, {
      ...content, own: true, status: 'sent',
      time: new Date().toLocaleTimeString('ru', { hour: '2-digit', minute: '2-digit' }),
    }]);
    requestAnimationFrame(() => {
      if (history.current) history.current.scrollTop = history.current.scrollHeight;
    });
  }

  return (
    <div className={styles.layout}>
      <aside>
        <Input type="search" aria-label="Поиск чатов" placeholder="Поиск чатов" value={search}
          onChange={event => setSearch(event.target.value)} />
        {dialogs.map((item, index) => {
          if (!item.name.toLowerCase().includes(search.trim().toLowerCase())) return null;
          const last = item.messages[item.messages.length - 1];
          return <ChatItem key={item.name} name={item.name} online={item.online} unread={item.unread}
            active={active === index} time={last.time} preview={preview(last)}
            onSelect={() => {
              if (active !== index) setMode(null);
              setActive(index);
              update(index, item.messages);
            }} />;
        })}
        {!dialogs.some(item => item.name.toLowerCase().includes(search.trim().toLowerCase())) && <State>Нет диалогов</State>}
      </aside>
      <div className={styles.thread}>
        <ChatHeader name={chat.name} online={chat.online} status={chat.status} />
        <div ref={history} className={styles.history} role="log" aria-label="Переписка">
          {chat.messages.map((message, index) => (
            <ChatMessage key={active + '-' + index} own={message.own} time={message.time} status={message.status}
              reply={message.reply} onRetry={() => update(active, chat.messages.map((item, i) =>
                i === index ? { ...item, status: 'sent' } : item))}>
              {message.recording && (message.recording.kind === 'voice'
                ? <VoiceMessage src={message.recording.file} duration={message.recording.duration} />
                : <VideoNote src={message.recording.file} duration={message.recording.duration} />)}
              {message.text}
              {message.files?.map((file, i) => <Attachment key={i} name={file.name} size={file.size} />)}
            </ChatMessage>
          ))}
        </div>
        {chat.online && <TypingIndicator name={chat.name} />}
        {mode && <ChatRecorder kind={mode} onCancel={() => setMode(null)}
          onSend={recording => send({ recording, text: '' })} />}
        {dialogs.map((dialog, index) => (
          <div key={dialog.name} hidden={active !== index || !!mode}>
            <Composer attachments={{ multiple: true, maxBytes: 20 * 1024 ** 2 }}
              extraActions={<>
                <Button type="button" size="small" variant="secondary" onClick={() => setMode('voice')}>
                  Голосовое
                </Button>
                <Button type="button" size="small" variant="secondary" onClick={() => setMode('circle')}>
                  Кружок
                </Button>
              </>}
              onSend={(text, files) => send({ text, files })} />
          </div>
        ))}
      </div>
    </div>
  );
}
