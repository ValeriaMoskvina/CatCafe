import React from 'react';
import styles from './ProgressBar.module.css';

export type ProgressVariant = 'health' | 'hunger' | 'happiness' | 'default';
export type ProgressSize = 'sm' | 'md' | 'lg';

export interface ProgressBarProps {
  value: number;
  variant?: ProgressVariant;
  size?: ProgressSize;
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

const sizeTrackClasses: Record<ProgressSize, string> = {
  sm: styles.trackSm,
  md: '',
  lg: styles.trackLg,
};

export const ProgressBar: React.FC<ProgressBarProps> = ({
  value,
  variant = 'default',
  size = 'md',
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
        className={`${styles.track} ${sizeTrackClasses[size]}`}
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
