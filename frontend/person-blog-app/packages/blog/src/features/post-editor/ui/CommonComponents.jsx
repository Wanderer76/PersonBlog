import { Button, Input, Select, Textarea } from '@/shared/ui';
import { useRef, useState } from 'react';
import styles from './CommonComponents.module.css';

export const TitleInput = (props) => (
    <Input label="Заголовок" name="title" {...props} />
);

export const ThumbnailEdit = ({ thumbnailUrl, onChange }) => {
    const inputRef = useRef(null);
    return (
        <div className={styles.formGroup}>
            <label>Заставка видео</label>
            <div className={styles.thumbnailContainer}>
                {thumbnailUrl ? (
                    <img
                        src={thumbnailUrl}
                        alt="Заставка видео"
                        className={styles.thumbnailImage}
                    />
                ) : (
                    <div className={styles.thumbnailPlaceholder}>
                        <span>🖼️</span>
                        <p>Заставка не доступна</p>
                    </div>
                )}
            </div>
            <div style={{ marginTop: '10px' }}>
                <input
                    type="file"
                    accept="image/*"
                    hidden
                    ref={inputRef}
                    onChange={onChange}
                />
                <Button type="button" variant="secondary" onClick={() => inputRef.current?.click()}>
                    Выбрать новую заставку
                </Button>
            </div>
        </div>
    );
};

export const ThumbnailUpload = ({ thumbnail, onChange }) => {
    const fileInputRef = useRef(null);

    const handleClick = () => {
        fileInputRef.current?.click();
    };

    // Определяем источник изображения
    const thumbnailSrc = typeof thumbnail === 'string'
        ? thumbnail
        : thumbnail instanceof File
            ? URL.createObjectURL(thumbnail)
            : null;

    return (
        <div className={styles.formGroup}>
            <label>{thumbnailSrc ? 'Заставка видео' : 'Превью (миниатюра)'}</label>

            <div
                className={`${styles.uploadThumbnail} ${thumbnailSrc ? styles.hasThumbnail : ''}`}
                onClick={handleClick}
            >
                {thumbnailSrc ? (
                    <>
                        <img
                            src={thumbnailSrc}
                            alt="Превью"
                            className={styles.thumbnailPreview}
                        />
                        <div className={styles.thumbnailOverlay}>
                            <span>✏️</span>
                            <p>Изменить изображение</p>
                        </div>
                    </>
                ) : (
                    <>
                        <span>📷</span>
                        <p>Выберите изображение</p>
                    </>
                )}
            </div>

            <input
                ref={fileInputRef}
                name="thumbnail"
                type="file"
                accept="image/*"
                hidden
                onChange={onChange}
            />
        </div>
    );
};

// Общий компонент для описания
export const DescriptionTextarea = (props) => (
    <Textarea label="Описание" name="description" {...props} />
);

export const CategoryMultiSelect = ({ options = [], value = [], onChange }) => {
  const [isOpen, setIsOpen] = useState(false);

  // Приводим value к массиву id (ожидаем, что value — массив id или объектов)
  const selectedIds = Array.isArray(value)
    ? value.map(v => (typeof v === 'object' && v !== null ? v.id : v))
    : [];

  const selectedOptions = Array.isArray(options)
    ? options.filter(opt => opt && selectedIds.includes(opt.id))
    : [];

  const toggleOption = (option) => {
    const isSelected = selectedIds.includes(option.id);

    // Обновляем массив ID
    const newSelectedIds = isSelected
      ? selectedIds.filter(id => id !== option.id) // удаляем
      : [...selectedIds, option.id]; // добавляем

    // Передаём только массив ID
    onChange({ target: { name: 'categories', value: newSelectedIds } });
  };

  const toggleDropdown = () => setIsOpen(prev => !prev);

  const handleBlur = (e) => {
    if (!e.relatedTarget || !e.currentTarget.contains(e.relatedTarget)) {
      setIsOpen(false);
    }
  };

  return (
    <div className={styles.formGroup}>
      <label>Категории</label>
      <div
        className={styles.multiselectContainer}
        onClick={toggleDropdown}
        tabIndex="0"
        onBlur={handleBlur}
      >
        {/* Отображение выбранных тегов */}
        <div className={styles.multiselectSelectedTags}>
          {selectedOptions.length === 0 ? (
            <span className={styles.placeholder}>Выберите категории</span>
          ) : (
            selectedOptions.map(opt => (
              <span key={opt.id} className={styles.tag}>
                {opt.title}
              </span>
            ))
          )}
        </div>

        {/* Стрелочка */}
        <div className={styles.dropdownTrigger}>
          <span className={styles.dropdownArrow}>▼</span>
        </div>

        {/* Выпадающий список */}
        {isOpen && (
          <ul className={styles.multiselectList}>
            {options.map((option) => (
              <li
                key={option.id}
                onClick={(e) => {
                  e.stopPropagation();
                  toggleOption(option); // ← передаём объект, но в onChange уйдёт только id
                }}
                className={selectedIds.includes(option.id) ? styles.selected : ''}
              >
                {option.title}
                {selectedIds.includes(option.id) && <span className={styles.checkmark}>✓</span>}
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  );
};

// Общий компонент для настроек приватности
export const PrivacySelect = ({ options, value, onChange }) => (
    <Select label="Настройки приватности" name="visibility" value={value} onChange={onChange}>
        {options?.map(option => (
            <option key={option.value} value={option.value}>{option.text}</option>
        ))}
    </Select>
);

// Общий компонент для кнопок действий
export const ActionButtons = ({
    onCancel,
    onSubmit,
    cancelText,
    submitText,
    isSubmitting = false
}) => (
    <div className={styles.actionButtons}>
        <Button type="button" variant="secondary"
            onClick={onCancel}
            disabled={isSubmitting}
        >
            {cancelText}
        </Button>
        <Button type="button"
            onClick={onSubmit}
            disabled={isSubmitting}
        >
            {isSubmitting ? 'Загрузка...' : submitText}
        </Button>
    </div>
);
