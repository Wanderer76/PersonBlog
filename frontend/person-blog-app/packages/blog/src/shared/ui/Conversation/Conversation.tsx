import { useState, type ReactNode } from 'react';
import { Button } from '../Button/Button';
import { Textarea } from '../Fields/Fields';
import { Alert } from '../Feedback/Feedback';
import { Attachment, FilePicker, type FilePickerProps } from '../Files/Files';
import styles from './Conversation.module.css';

interface PersonProps {
  name: string;
  avatar?: string;
  online?: boolean;
}

export function Avatar({ name, avatar, online }: PersonProps) {
  return (
    <span className={styles.avatar} aria-hidden="true">
      {avatar ? <img src={avatar} alt="" /> : Array.from(name.trim())[0]?.toUpperCase() || '?'}
      {online && <span className={styles.online} />}
    </span>
  );
}

interface ComposerProps {
  onSend: (text: string, files: File[]) => Promise<void> | void;
  onCancel?: () => void;
  placeholder?: string;
  attachments?: Pick<FilePickerProps, 'accept' | 'maxBytes' | 'multiple'>;
  disabled?: boolean;
  sendOnEnter?: boolean;
  extraActions?: ReactNode;
}

export function Composer({
  onSend, onCancel, placeholder = 'Напишите сообщение…', attachments, disabled, sendOnEnter = true, extraActions,
}: ComposerProps) {
  const [draft, setDraft] = useState('');
  const [files, setFiles] = useState<File[]>([]);
  const [pending, setPending] = useState(false);
  const [failed, setFailed] = useState(false);
  const blocked = pending || disabled;

  async function send() {
    if (blocked || (!draft.trim() && !files.length)) return;
    setPending(true);
    setFailed(false);
    try {
      await onSend(draft.trim(), files);
      setDraft('');
      setFiles([]);
    } catch {
      setFailed(true);
    } finally {
      setPending(false);
    }
  }

  return (
    <div className={styles.composer}>
      <Textarea rows={2} aria-label={placeholder} placeholder={placeholder}
        value={draft} disabled={disabled} readOnly={pending} onChange={event => setDraft(event.target.value)}
        onKeyDown={event => {
          if (sendOnEnter && event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
            event.preventDefault();
            void send();
          }
        }} />
      {files.map((file, index) => (
        <Attachment key={index} name={file.name} size={file.size}
          onRemove={blocked ? undefined : () => setFiles(files.filter((_, i) => i !== index))} />
      ))}
      {failed && <Alert>Не удалось отправить. Попробуйте ещё раз.</Alert>}
      <div className={styles.actions}>
        {attachments && <FilePicker {...attachments} compact disabled={blocked} label="Прикрепить"
          onFiles={selected => setFiles(attachments.multiple ? [...files, ...selected] : selected)} />}
        {!blocked && extraActions}
        {onCancel && <Button type="button" variant="ghost" disabled={blocked} onClick={onCancel}>Отмена</Button>}
        <Button type="button" disabled={disabled || (!draft.trim() && !files.length)} loading={pending}
          onClick={() => void send()}>Отправить</Button>
      </div>
    </div>
  );
}

interface CommentItemProps extends PersonProps {
  time: string;
  children: ReactNode;
  actions?: ReactNode;
  replies?: ReactNode;
}

export function CommentItem({ name, avatar, time, children, actions, replies }: CommentItemProps) {
  return (
    <article className={styles.comment}>
      <Avatar name={name} avatar={avatar} />
      <div>
        <header className={styles.row}><strong>{name}</strong><small>{time}</small></header>
        <div className={styles.text}>{children}</div>
        {actions}
        {replies && <div className={styles.replies}>{replies}</div>}
      </div>
    </article>
  );
}

interface ChatItemProps extends PersonProps {
  preview: string;
  time: string;
  unread?: number;
  active?: boolean;
  onSelect: () => void;
}

export function ChatItem({ name, avatar, online, preview, time, unread, active, onSelect }: ChatItemProps) {
  return (
    <button type="button" className={styles.chat} aria-current={active || undefined} onClick={onSelect}>
      <Avatar name={name} avatar={avatar} online={online} />
      <span className={styles.summary}>
        <strong>{name}{online && <span className={styles.srOnly}> в сети</span>}</strong>
        <span>{preview}</span>
      </span>
      <span className={styles.meta}>
        <small>{time}</small>
        {!!unread && <b aria-label={'Непрочитанных сообщений: ' + unread}>{unread}</b>}
      </span>
    </button>
  );
}

interface ChatHeaderProps extends PersonProps {
  status?: string;
  actions?: ReactNode;
}

export function ChatHeader({ name, avatar, online, status, actions }: ChatHeaderProps) {
  return (
    <header className={styles.header}>
      <Avatar name={name} avatar={avatar} online={online} />
      <div className={styles.summary}>
        <strong>{name}</strong>
        <span>{status ?? (online ? 'В сети' : 'Не в сети')}</span>
      </div>
      {actions}
    </header>
  );
}

const delivery = {
  sending: 'Отправляется…',
  sent: 'Отправлено',
  read: 'Прочитано',
  failed: 'Не отправлено',
};

interface ChatMessageProps {
  own?: boolean;
  author?: string;
  time: string;
  status?: keyof typeof delivery;
  reply?: ReactNode;
  children: ReactNode;
  onRetry?: () => void;
}

export function ChatMessage({ own, author, time, status, reply, children, onRetry }: ChatMessageProps) {
  return (
    <article className={styles.message} data-own={own}>
      {author && <strong>{author}</strong>}
      {reply && <blockquote>{reply}</blockquote>}
      <div className={styles.text}>{children}</div>
      <footer className={styles.row}>
        <small>{time}</small>
        {status && <small role="status" className={status === 'failed' ? styles.failed : undefined}>{delivery[status]}</small>}
        {status === 'failed' && onRetry && (
          <Button type="button" variant="secondary" size="small" onClick={onRetry}>Повторить</Button>
        )}
      </footer>
    </article>
  );
}

export function TypingIndicator({ name }: { name: string }) {
  return <small role="status" className={styles.typing}>{name} печатает…</small>;
}
