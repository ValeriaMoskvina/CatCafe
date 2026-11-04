import React, { useId } from 'react';
import styles from './Input.module.css';

export interface InputProps extends React.InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  hint?: string;
  error?: string;
  leftIcon?: React.ReactNode;
  rightElement?: React.ReactNode;
}

export const Input: React.FC<InputProps> = ({
  label,
  hint,
  error,
  leftIcon,
  rightElement,
  id,
  className,
  ...inputProps
}) => {
  const generatedId = useId();
  const inputId = id || generatedId;
  const errorId = `${inputId}-error`;

  const inputClassNames = [
    styles.input,
    leftIcon ? styles.inputHasLeftIcon : '',
    rightElement ? styles.inputHasRightElement : '',
    error ? styles.hasError : '',
    className || '',
  ]
    .filter(Boolean)
    .join(' ');

  return (
    <div className={styles.container}>
      {(label || hint) && (
        <div className={styles.labelRow}>
          {label && (
            <label htmlFor={inputId} className={styles.label}>
              {label}
            </label>
          )}
          {hint && <span className={styles.hint}>{hint}</span>}
        </div>
      )}

      <div className={styles.inputWrapper}>
        {leftIcon && <span className={styles.leftIcon}>{leftIcon}</span>}
        <input
          id={inputId}
          className={inputClassNames}
          aria-invalid={Boolean(error)}
          aria-describedby={error ? errorId : undefined}
          {...inputProps}
        />
        {rightElement && <div className={styles.rightElement}>{rightElement}</div>}
      </div>

      {error && (
        <div id={errorId} className={styles.errorMessage} role="alert">
          <span>{error}</span>
        </div>
      )}
    </div>
  );
};

