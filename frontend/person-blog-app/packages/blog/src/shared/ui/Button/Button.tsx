import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { Link, type LinkProps } from 'react-router-dom';
import styles from './Button.module.css';

type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'ghost' | 'filter';
type ButtonSize = 'small' | 'medium' | 'large';

interface Appearance {
  variant?: ButtonVariant;
  size?: ButtonSize;
  fullWidth?: boolean;
  className?: string;
}

export interface ButtonProps extends Appearance, ButtonHTMLAttributes<HTMLButtonElement> {
  children: ReactNode;
  loading?: boolean;
}

function buttonClass({ variant = 'primary', size = 'medium', fullWidth, className }: Appearance) {
  return [styles.button, styles[variant], styles[size], fullWidth && styles.fullWidth, className]
    .filter(Boolean).join(' ');
}

export const Button = ({ variant, size, fullWidth, loading, disabled, children, className, ...props }: ButtonProps) => (
  <button
    {...props}
    className={buttonClass({ variant, size, fullWidth, className })}
    disabled={disabled || loading}
    aria-busy={loading || props['aria-busy']}
  >
    {children}
    {loading && <span className={styles.spinner} aria-hidden="true" />}
  </button>
);

export const ButtonLink = ({ variant, size, fullWidth, className, ...props }: LinkProps & Appearance) => (
  <Link {...props} className={buttonClass({ variant, size, fullWidth, className })} />
);

export const CloseButton = (props: Omit<ButtonProps, 'children' | 'variant' | 'size'>) => (
  <Button
    type="button"
    aria-label="Закрыть"
    {...props}
    variant="secondary"
    className={[styles.close, props.className].filter(Boolean).join(' ')}
  >
    <svg width="18" height="18" viewBox="0 0 18 18" aria-hidden="true" focusable="false">
      <path d="M4 4l10 10M14 4L4 14" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" />
    </svg>
  </Button>
);
