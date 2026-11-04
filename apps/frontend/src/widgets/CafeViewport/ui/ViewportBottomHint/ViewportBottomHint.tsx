import React from 'react';
import styles from './ViewportBottomHint.module.css';

export const ViewportBottomHint: React.FC = () => {
  return (
    <div className={styles.bottomOverlay}>
      <div className={styles.hintPill}>
        <span>💡 Нажмите на котика на карте или в списке, чтобы покормить или погладить его</span>
      </div>
    </div>
  );
};
