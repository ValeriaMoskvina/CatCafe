import React from 'react';
import styles from './Badge.module.css';

export type BadgeVariant = 'sage' | 'caramel' | 'gold' | 'error' | 'neutral';

export interface BadgeProps {
  children: React.ReactNode;
  variant?: BadgeVariant;
  withDot?: boolean;
  className?: string;
}

const variantClasses: Record<BadgeVariant, string> = {
  sage: styles.variantSage,
  caramel: styles.variantCaramel,
  gold: styles.variantGold,
  error: styles.variantError,
  neutral: styles.variantNeutral,
};

export const Badge: React.FC<BadgeProps> = ({
  children,
  variant = 'neutral',
  withDot = false,
  className,
}) => {
  return (
    <span className={`${styles.badge} ${variantClasses[variant]} ${className || ''}`}>
      {withDot && <span className={styles.dot} />}
      {children}
    </span>
  );
};

