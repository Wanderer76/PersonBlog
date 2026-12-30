# UI-кит блога

Запустите `npm run dev` из каталога пакета `blog` и откройте [витрину](http://localhost:3000/ui-kit.html). Она использует локальные данные. Отдельная HTML-страница доступна через Vite при разработке.

## Тема

Цвета, размеры, отступы, скругления, тени и кольцо фокуса определены в [tokens.css](../../app/styles/tokens.css). Блог и витрина подключают их через [index.css](../../app/styles/index.css). Цвета основного действия задаются парой `--color-brand-500` и `--color-on-brand`, цвет при наведении задаёт `--color-brand-600`. Для изменения геометрии используйте `--button-radius`, `--control-radius` и `--control-height`.

## Использование

Импортируйте компоненты из `@/shared/ui`. В стилях страницы задавайте расположение элементов. Внешний вид и состояния меняйте в CSS-модуле компонента.

```tsx
import { Button, Input, Select, Textarea } from '@/shared/ui';

<form onSubmit={save}>
  <Input label="Название" name="title" error={errors.title} required />
  <Textarea label="Описание" name="description" hint="До 500 символов" maxLength={500} />
  <Select label="Доступ" name="visibility">
    <option value="public">Все</option>
    <option value="private">Только я</option>
  </Select>
  <Button type="button" variant="secondary" onClick={cancel}>Отмена</Button>
  <Button type="submit" loading={saving}>Сохранить</Button>
</form>
```

- `Button` поддерживает варианты `primary`, `secondary`, `ghost`, `danger`, `filter` и размеры `small`, `medium`, `large`. Для фильтра передавайте `aria-pressed`. Свойство `loading` блокирует повторное нажатие. Внутри формы явно задавайте `type`.
- `ButtonLink` принимает свойства `Link` из React Router. У `CloseButton` есть стандартная подпись для экранного диктора. Для уточнения действия передайте `aria-label`.
- `Input`, `Textarea` и `Select` поддерживают нативные свойства и `ref`. Подпись связывается с полем через `id`. При ошибке сообщение заменяет подсказку и поле получает `aria-invalid`. Для самостоятельного поля укажите `aria-label` или внешнюю подпись с `htmlFor`.
- `Tabs` принимает `items` с полями `id` и `label`, текущий `activeTab` и обработчик `onChange`. Для клавиатуры доступны стрелки, Home и End.
- `Alert` выводит сообщение об ошибке. `State` показывает состояние списка или страницы через `kind="loading"`, `kind="empty"` или `kind="error"`. Передайте `title` для заголовка, `action` для действия и `panel` для оформления в виде карточки.

## Файлы и вложения

На вкладке «Файлы» можно перетащить несколько файлов, удалить их из списка, изменить прогресс и повторить загрузку на примере с ошибкой. Все данные витрины хранятся в памяти страницы.

- FilePicker открывает системный диалог и принимает файлы перетаскиванием. Компактный режим compact выводит кнопку. accept принимает расширения, MIME-типы и маски вида image/*. maxBytes задаёт предел в байтах для одного файла. При multiple компонент отдаёт через onFiles массив прошедших проверку файлов и показывает ошибки для остальных.
- Attachment отображает имя и размер в байтах, preview для миниатюры, href для скачивания, progress от 0 до 100, error для ошибки. Передайте обработчики onRetry и onRemove для действий с вложением. Загрузкой и адресами файлов управляет вызывающий код.

## Комментарии и чаты

CommentItem принимает автора name, изображение avatar, время time и текст в children. Передайте кнопки или форму ответа в actions, вложенные комментарии в replies.

Composer вызывает onSend(text, files) при нажатии кнопки или Enter. Shift+Enter добавляет строку. Для многострочного режима с отправкой только кнопкой передайте sendOnEnter={false}. Во время ожидания Promise форма блокируется, при успехе очищается. При отклонении Promise текст и файлы сохраняются для повторной отправки.

```tsx
import { ChatHeader, ChatMessage, Composer } from '@/shared/ui';

<ChatHeader name={contact.name} online={contact.online} />
<div role="log" aria-label="Переписка">
  {messages.map(item => (
    <ChatMessage key={item.id} own={item.own} time={item.time}
      status={item.status} reply={item.quote} onRetry={() => retry(item.id)}>
      {item.text}
    </ChatMessage>
  ))}
</div>
<Composer attachments={{ multiple: true, maxBytes: 20 * 1024 ** 2 }}
  onSend={(text, files) => sendMessage(chatId, text, files)} />
```

ChatItem отображает диалог с последним сообщением, временем и счётчиком непрочитанного. Передавайте active и onSelect для переключения. ChatMessage поддерживает статусы sending, sent, read и failed. Для групповых чатов доступны author у сообщения и status у ChatHeader. TypingIndicator выводите на время набора текста собеседником.

Для независимых черновиков в нескольких диалогах сохраняйте экземпляры Composer при переключении. Пример есть в [Examples.tsx](../../app/ui-kit/Examples.tsx). Витрина имитирует доставку локально. При подключении сервера используйте события приложения для статусов, отправки и повторных попыток.

## Голосовые сообщения и видеокружки

На вкладке «Чаты» нажмите «Голосовое» или «Кружок». После разрешения доступа запись начинается сразу. Нажмите «Остановить», чтобы проверить результат. «Отправить» добавляет сообщение в текущий диалог витрины, «Отмена» возвращает к черновику. Автоматическая остановка срабатывает через 5 минут для аудио и через 60 секунд для видео.

ChatRecorder принимает kind со значением voice или circle, обработчики onCancel и onSend. Показывайте его по действию пользователя и размонтируйте при смене диалога. Для доступа к устройствам нужен HTTPS или localhost. Видеокружок использует фронтальную камеру и микрофон. Круглая обрезка применяется при показе, исходный видеофайл сохраняется целиком.

В onSend приходит ChatRecording с полями kind, file и duration в секундах. Для отправки используйте MIME-тип file.type, который выбрал браузер. При ошибке отклоните Promise, чтобы форма сохранила запись для повтора. При успешной отправке компонент вызывает onCancel для закрытия панели.

VoiceMessage и VideoNote принимают локальный Blob или адрес файла в src. Передавайте duration для показа времени до загрузки метаданных. Пример подключения кнопок записи к Composer через extraActions есть в [Examples.tsx](../../app/ui-kit/Examples.tsx).
