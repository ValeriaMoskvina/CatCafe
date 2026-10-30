import React from 'react';
import styles from './ProgressBar.module.css';

export type ProgressVariant = 'health' | 'hunger' | 'happiness' | 'default';

export interface ProgressBarProps {
  value: number; // 0 to 100
  variant?: ProgressVariant;
  label?: React.ReactNode;
  showValue?: boolean;
  className?: string;
}

const variantFillClasses: Record<ProgressVariant, string> = {
  health: styles.fillHealth,
  hunger: styles.fillHunger,
  happiness: styles.fillHappiness,
  default: styles.fillDefault,
};

export const ProgressBar: React.FC<ProgressBarProps> = ({
  value,
  variant = 'default',
  label,
  showValue = false,
  className,
}) => {
  const clampedValue = Math.min(100, Math.max(0, value));

  return (
    <div className={`${styles.wrapper} ${className || ''}`}>
      {(label || showValue) && (
        <div className={styles.header}>
          {label && <div className={styles.label}>{label}</div>}
          {showValue && <span className={styles.value}>{Math.round(clampedValue)}%</span>}
        </div>
      )}
      <div
        className={styles.track}
        role="progressbar"
        aria-valuenow={Math.round(clampedValue)}
        aria-valuemin={0}
        aria-valuemax={100}
      >
        <div
          className={`${styles.fill} ${variantFillClasses[variant]}`}
          style={{ width: `${clampedValue}%` }}
        />
      </div>
    </div>
  );
};

