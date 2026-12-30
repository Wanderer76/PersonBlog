import { type KeyboardEvent, type ReactNode, useRef } from 'react';
import styles from './Tabs.module.css';

interface TabItem {
  id: string;
  label: string;
}

interface TabsProps {
  activeTab: string;
  onChange: (tabId: string) => void;
  items: TabItem[];
  rightAction?: ReactNode;
  ariaLabel?: string;
}

export const Tabs = ({ activeTab, onChange, items, rightAction, ariaLabel = 'Разделы профиля' }: TabsProps) => {
  const tabRefs = useRef<Record<string, HTMLButtonElement | null>>({});

  const handleKeyDown = (event: KeyboardEvent<HTMLButtonElement>, currentIndex: number) => {
    let nextIndex: number | null = null;
    if (event.key === 'ArrowRight') nextIndex = (currentIndex + 1) % items.length;
    if (event.key === 'ArrowLeft') nextIndex = (currentIndex - 1 + items.length) % items.length;
    if (event.key === 'Home') nextIndex = 0;
    if (event.key === 'End') nextIndex = items.length - 1;
    if (nextIndex === null) return;

    event.preventDefault();
    const nextTab = items[nextIndex];
    if (!nextTab) return;
    onChange(nextTab.id);
    tabRefs.current[nextTab.id]?.focus();
  };

  return (
    <div className={styles.tabsContainer}>
      <div className={styles.tabButtons} role="tablist" aria-label={ariaLabel}>
        {items.map((tab, index) => (
          <button
            key={tab.id}
            ref={node => { tabRefs.current[tab.id] = node; }}
            type="button"
            role="tab"
            aria-selected={activeTab === tab.id}
            tabIndex={activeTab === tab.id ? 0 : -1}
            className={styles.tabButton}
            onClick={() => onChange(tab.id)}
            onKeyDown={event => handleKeyDown(event, index)}
          >
            {tab.label}
          </button>
        ))}
      </div>
      {rightAction && <div className={styles.tabsAction}>{rightAction}</div>}
    </div>
  );
};
