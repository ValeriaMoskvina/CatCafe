import React from 'react';
import { Cat, Eye } from 'lucide-react';
import { getCatCountWord } from '../../render/palette';
import styles from './ViewportTopBar.module.css';

export interface ViewportTopBarProps {
  catCount: number;
  showNames: boolean;
  onToggleNames: () => void;
}

export const ViewportTopBar: React.FC<ViewportTopBarProps> = ({
  catCount,
  showNames,
  onToggleNames,
}) => {
  return (
    <div className={styles.topOverlay}>
      <div className={styles.badgeGroup}>
        <div className={styles.infoBadge}>
          <Cat size={14} />
          <span>
            В кафе: {catCount} {getCatCountWord(catCount)}
          </span>
        </div>
      </div>

      <div className={styles.controlsGroup}>
        <button
          type="button"
          className={`${styles.iconBtn} ${showNames ? styles.iconBtnActive : ''}`}
          onClick={onToggleNames}
          title={showNames ? 'Скрыть клички' : 'Показать клички'}
        >
          <Eye size={18} />
        </button>
      </div>
    </div>
  );
};
