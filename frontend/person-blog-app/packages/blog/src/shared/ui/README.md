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
