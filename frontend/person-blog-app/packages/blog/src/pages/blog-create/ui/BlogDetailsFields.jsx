import { Input, Textarea } from '@/shared/ui';
import styles from '@/pages/post-create/ui/CreatePostForm.module.css';

const BlogDetailsFields = ({ title, description, onChange }) => (
    <section className={styles.detailsColumn} aria-label="Информация о блоге">
        <div className={styles.sectionHeading}>
            <span className={styles.stepNumber}>2</span>
            <div>
                <h2>О блоге</h2>
                <p>Название и краткое описание</p>
            </div>
        </div>

        <Input
            label="Название"
            id="blog-title"
            type="text"
            placeholder="Например, Путешествия по Уралу"
            name="title"
            value={title}
            onChange={onChange}
            autoComplete="off"
            required
        />

        <Textarea
            label="Описание"
            id="blog-description"
            rows={6}
            placeholder="Расскажите, какие публикации здесь появятся"
            name="description"
            value={description}
            onChange={onChange}
        />
    </section>
);

export default BlogDetailsFields;
