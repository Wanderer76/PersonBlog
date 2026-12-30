import { useState } from 'react';
import '../styles/index.css';
import { Alert, Button, ButtonLink, CloseButton, Input, Select, State, Tabs, Textarea } from '@/shared/ui';
import { ChatExample, CommentsExample, FilesExample } from './Examples';
import styles from './Showcase.module.css';

const sections = [
  { id: 'controls', label: 'Кнопки' },
  { id: 'fields', label: 'Формы' },
  { id: 'feedback', label: 'Состояния' },
  { id: 'files', label: 'Файлы' },
  { id: 'comments', label: 'Комментарии' },
  { id: 'chat', label: 'Чаты' },
];

export function Showcase() {
  const [section, setSection] = useState('controls');
  const [filter, setFilter] = useState('Все');
  const [title, setTitle] = useState('');
  const [loading, setLoading] = useState(false);

  return (
    <main className={styles.page}>
      <h1>UI-кит блога</h1>
      <Tabs items={sections} activeTab={section} onChange={setSection} ariaLabel="Компоненты" />
      <section role="tabpanel" aria-label={sections.find(item => item.id === section)?.label} className={styles.panel}>
        {section === 'controls' && (
          <>
            <h2>Действия</h2>
            <div className={styles.row}>
              <Button onClick={() => setLoading(true)} loading={loading}>{loading ? 'Публикуем…' : 'Опубликовать'}</Button>
              <Button variant="secondary" onClick={() => setLoading(false)}>Отмена</Button>
              <Button variant="danger">Удалить</Button>
              <Button variant="ghost">Изменить</Button>
              <CloseButton onClick={() => setLoading(false)} />
            </div>
            <h2>Размеры и состояния</h2>
            <div className={styles.row}>
              <Button size="small">Маленькая</Button>
              <Button>Средняя</Button>
              <Button size="large">Большая</Button>
              <Button disabled>Недоступно</Button>
              <Button loading>Сохранение</Button>
            </div>
            <h2>Фильтры ленты</h2>
            <div className={styles.row}>
              {['Все', 'Видео', 'Статьи'].map(item => (
                <Button key={item} variant="filter" aria-pressed={filter === item} onClick={() => setFilter(item)}>
                  {item}
                </Button>
              ))}
            </div>
          </>
        )}
        {section === 'fields' && (
          <form onSubmit={event => event.preventDefault()}>
            <Input label="Название" required value={title} maxLength={80}
              hint={title.length + ' из 80'} onChange={event => setTitle(event.target.value)}
              error={title && !title.trim() ? 'Введите название' : undefined} />
            <Textarea label="Описание" placeholder="О чём эта публикация?" />
            <Select label="Кто видит публикацию">
              <option>Все</option>
              <option>Подписчики</option>
              <option>Только я</option>
            </Select>
            <Input label="Автор" defaultValue="Редакция" readOnly />
            <Input label="Адрес" disabled placeholder="Появится после публикации" />
            <Input label="Обложка" error="Добавьте ссылку на изображение" />
            <Button fullWidth type="reset" variant="secondary" onClick={() => setTitle('')}>Очистить</Button>
          </form>
        )}
        {section === 'files' && <FilesExample />}
        {section === 'comments' && <CommentsExample />}
        {section === 'chat' && <ChatExample />}
        {section === 'feedback' && (
          <div className={styles.feedback}>
            <State panel kind="loading">Загрузка публикаций…</State>
            <State panel title="Публикаций пока нет" action={
              <ButtonLink to="/editor" onClick={() => setSection('fields')}>Создать публикацию</ButtonLink>
            }>Опубликуйте первую запись в блоге.</State>
            <State panel kind="error" title="Не удалось загрузить публикации">
              Проверьте подключение к сети.
            </State>
            <Alert>Не удалось сохранить изменения. Попробуйте ещё раз.</Alert>
          </div>
        )}
      </section>
    </main>
  );
}
