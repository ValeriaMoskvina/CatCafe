import React from 'react';
import { Sparkles } from 'lucide-react';
import styles from './ViewportEmptyState.module.css';

export const ViewportEmptyState: React.FC = () => {
  return (
    <div className={styles.emptyState}>
      <Sparkles size={40} className={styles.emptyIcon} />
      <span className={styles.emptyText}>Кафе ждёт первых пушистых гостей</span>
    </div>
  );
};
