import { useId, useRef, useState, type ReactNode } from 'react';
import { Button, CloseButton } from '../Button/Button';
import { Alert } from '../Feedback/Feedback';
import styles from './Files.module.css';

export interface FilePickerProps {
  onFiles: (files: File[]) => void;
  accept?: string;
  multiple?: boolean;
  maxBytes?: number;
  disabled?: boolean;
  compact?: boolean;
  label?: string;
  hint?: string;
}

export function FilePicker({
  onFiles, accept, multiple, maxBytes, disabled, compact, label = 'Добавить файл', hint,
}: FilePickerProps) {
  const input = useRef<HTMLInputElement>(null);
  const description = useId();
  const [dragging, setDragging] = useState(false);
  const [error, setError] = useState('');

  function select(list: FileList | null) {
    if (disabled || !list?.length) return;
    const types = accept?.toLowerCase().split(',').map(type => type.trim()).filter(Boolean);
    const errors: string[] = [];
    const files = Array.from(list).filter(file => {
      if (maxBytes !== undefined && file.size > maxBytes) {
        errors.push(file.name + ' превышает ' + formatBytes(maxBytes));
        return false;
      }
      const mime = file.type.toLowerCase();
      if (types?.length && !types.some(type => {
        if (type.startsWith('.')) return file.name.toLowerCase().endsWith(type);
        return type.endsWith('/*') ? mime.startsWith(type.slice(0, -1)) : mime === type;
      })) {
        errors.push(file.name + ' — недопустимый формат');
        return false;
      }
      return true;
    });
    if (!multiple && list.length > 1) {
      setError('Выберите один файл');
      return;
    }
    setError(errors.join('. '));
    if (files.length) onFiles(files);
  }

  return (
    <div className={styles.picker}>
      <input hidden ref={input} type="file" multiple={multiple} accept={accept} disabled={disabled}
        onChange={event => {
          select(event.currentTarget.files);
          event.currentTarget.value = '';
        }} />
      {compact ? (
        <Button type="button" variant="secondary" size="small" disabled={disabled}
          onClick={() => input.current?.click()}>{label}</Button>
      ) : (
        <button type="button" className={styles.zone} disabled={disabled}
          aria-describedby={hint ? description : undefined}
          data-dragging={dragging}
          onClick={() => input.current?.click()}
          onDragOver={event => { event.preventDefault(); setDragging(!disabled); }}
          onDragLeave={() => setDragging(false)}
          onDrop={event => {
            event.preventDefault();
            setDragging(false);
            select(event.dataTransfer.files);
          }}>
          <span aria-hidden="true">↑</span>
          <strong>{label}</strong>
          {hint && <small id={description}>{hint}</small>}
        </button>
      )}
      {error && <Alert>{error}</Alert>}
    </div>
  );
}

function formatBytes(bytes: number) {
  const units = ['Б', 'КБ', 'МБ', 'ГБ', 'ТБ'];
  let index = 0;
  while (bytes >= 1024 && index < units.length - 1) {
    bytes /= 1024;
    index++;
  }
  return bytes.toLocaleString('ru', { maximumFractionDigits: 1 }) + ' ' + units[index];
}

export interface AttachmentProps {
  name: string;
  size?: number;
  href?: string;
  progress?: number;
  error?: string;
  preview?: ReactNode;
  onRemove?: () => void;
  onRetry?: () => void;
}

export function Attachment({ name, size, href, progress, error, preview, onRemove, onRetry }: AttachmentProps) {
  return (
    <div className={styles.file}>
      {preview}
      <div className={styles.details}>
        {href ? <a href={href} download={name}>{name}</a> : <strong>{name}</strong>}
        {size !== undefined && <small>{formatBytes(size)}</small>}
        {error ? <span role="alert">{error}</span> : progress !== undefined && (
          <progress aria-label={'Загрузка ' + name} value={progress} max={100} />
        )}
      </div>
      {error && onRetry && <Button type="button" variant="secondary" size="small" onClick={onRetry}>Повторить</Button>}
      {onRemove && <CloseButton aria-label={'Убрать ' + name} onClick={onRemove} />}
    </div>
  );
}
