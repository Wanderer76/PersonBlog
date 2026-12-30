import { FilePicker } from '@/shared/ui';
import styles from '@/pages/post-create/ui/CreatePostForm.module.css';

const BlogCoverUpload = ({ file, imagePreview, disabled, onSelect }) => {
    const picker = (
        <FilePicker
            accept="image/jpeg,image/png,image/webp"
            disabled={disabled}
            compact={Boolean(imagePreview)}
            label={imagePreview ? 'Заменить' : 'Выберите изображение'}
            hint="или перетащите его в эту область"
            onFiles={([selected]) => onSelect(selected)}
        />
    );

    return (
        <section className={styles.mediaColumn} aria-label="Обложка блога">
            <div className={styles.sectionHeading}>
                <span className={styles.stepNumber}>1</span>
                <div>
                    <h2>Обложка</h2>
                    <p>Изображение в формате JPG, PNG или WebP</p>
                </div>
            </div>

            {!imagePreview ? picker : (
                <div className={styles.previewContainer}>
                    <img
                        src={imagePreview}
                        alt="Предпросмотр обложки блога"
                        className={styles.videoPreview}
                        style={{ objectFit: 'cover' }}
                    />
                    <div className={styles.fileDetails}>
                        <div>
                            <strong title={file?.name ?? 'Текущая обложка'}>
                                {file?.name ?? 'Текущая обложка'}
                            </strong>
                            <span>Обложка блога</span>
                        </div>
                        {picker}
                    </div>
                </div>
            )}
        </section>
    );
};

export default BlogCoverUpload;
