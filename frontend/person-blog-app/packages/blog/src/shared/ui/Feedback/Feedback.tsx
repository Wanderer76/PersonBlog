import type { ReactNode } from 'react';
import styles from './Feedback.module.css';

interface FeedbackProps {
  children?: ReactNode;
  className?: string;
}

export function Alert({ children, className }: FeedbackProps) {
  return <div role="alert" className={[styles.alert, className].filter(Boolean).join(' ')}>{children}</div>;
}

interface StateProps extends FeedbackProps {
  kind?: 'empty' | 'loading' | 'error';
  title?: ReactNode;
  action?: ReactNode;
  panel?: boolean;
}

export function State({ kind = 'empty', title, action, panel, children, className }: StateProps) {
  return (
    <div
      role={kind === 'error' ? 'alert' : 'status'}
      className={[styles.state, kind === 'error' && styles.error, panel && styles.panel, className].filter(Boolean).join(' ')}
    >
      {kind === 'loading' && <span aria-hidden="true" className={styles.spinner} />}
      {title && <h2>{title}</h2>}
      {children && <div>{children}</div>}
      {action && <div className={styles.action}>{action}</div>}
    </div>
  );
}
