import { forwardRef, useId, type ComponentPropsWithoutRef, type ReactNode } from 'react';
import styles from './Fields.module.css';

interface FieldProps {
  label?: ReactNode;
  hint?: ReactNode;
  error?: ReactNode;
  fieldClassName?: string;
}

type ControlProps = FieldProps & Pick<ComponentPropsWithoutRef<'input'>,
  'id' | 'className' | 'aria-describedby' | 'aria-invalid'>;

function useField({ id, className, error, hint, 'aria-describedby': description, 'aria-invalid': invalid }: ControlProps) {
  const generatedId = useId();
  const controlId = id ?? generatedId;
  const messageId = error || hint ? controlId + '-message' : undefined;
  return {
    id: controlId,
    className: [styles.control, className].filter(Boolean).join(' '),
    'aria-invalid': error ? true : invalid,
    'aria-describedby': [description, messageId].filter(Boolean).join(' ') || undefined,
  };
}

function Field({ label, hint, error, fieldClassName, id, children }: FieldProps & { id: string; children: ReactNode }) {
  if (!label && !hint && !error && !fieldClassName) return children;

  return (
    <div className={[styles.field, fieldClassName].filter(Boolean).join(' ')}>
      {label && <label htmlFor={id}>{label}</label>}
      {children}
      {(error || hint) && (
        <div id={id + '-message'} className={error ? styles.error : styles.hint} role={error ? 'alert' : undefined}>
          {error || hint}
        </div>
      )}
    </div>
  );
}

export const Input = forwardRef<HTMLInputElement, FieldProps & ComponentPropsWithoutRef<'input'>>(
  ({ label, hint, error, fieldClassName, ...props }, ref) => {
    const control = useField({ ...props, hint, error });
    return (
      <Field {...{ label, hint, error, fieldClassName }} id={control.id}>
        <input ref={ref} {...props} {...control} />
      </Field>
    );
  }
);
Input.displayName = 'Input';

export const Textarea = forwardRef<HTMLTextAreaElement, FieldProps & ComponentPropsWithoutRef<'textarea'>>(
  ({ label, hint, error, fieldClassName, ...props }, ref) => {
    const control = useField({ ...props, hint, error });
    return (
      <Field {...{ label, hint, error, fieldClassName }} id={control.id}>
        <textarea ref={ref} rows={4} {...props} {...control} />
      </Field>
    );
  }
);
Textarea.displayName = 'Textarea';

export const Select = forwardRef<HTMLSelectElement, FieldProps & ComponentPropsWithoutRef<'select'>>(
  ({ label, hint, error, fieldClassName, ...props }, ref) => {
    const control = useField({ ...props, hint, error });
    return (
      <Field {...{ label, hint, error, fieldClassName }} id={control.id}>
        <select ref={ref} {...props} {...control} />
      </Field>
    );
  }
);
Select.displayName = 'Select';
