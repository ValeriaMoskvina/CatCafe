import React from 'react';
import { useToastStore, ToastType } from './toastStore';
import { AlertCircle, CheckCircle2, AlertTriangle, Info, X } from 'lucide-react';
import styles from './ToastContainer.module.css';

const getToastClass = (type: ToastType): string => {
  switch (type) {
    case 'success':
      return styles.toastSuccess;
    case 'error':
      return styles.toastError;
    case 'warning':
      return styles.toastWarning;
    case 'info':
    default:
      return styles.toastInfo;
  }
};

const renderIcon = (type: ToastType) => {
  switch (type) {
    case 'success':
      return <CheckCircle2 size={18} color="var(--color-secondary)" />;
    case 'error':
      return <AlertCircle size={18} color="#ba1a1a" />;
    case 'warning':
      return <AlertTriangle size={18} color="#b45309" />;
    case 'info':
    default:
      return <Info size={18} color="var(--color-primary)" />;
  }
};

export const ToastContainer: React.FC = () => {
  const { toasts, removeToast } = useToastStore();

  if (toasts.length === 0) {
    return null;
  }

  return (
    <div className={styles.toastViewport} aria-live="polite">
      {toasts.map((toast) => (
        <div
          key={toast.id}
          className={`${styles.toastItem} ${getToastClass(toast.type)}`}
          role="alert"
        >
          <div className={styles.iconWrapper}>{renderIcon(toast.type)}</div>
          <div className={styles.contentWrapper}>
            {toast.title && <div className={styles.title}>{toast.title}</div>}
            <div className={styles.message}>{toast.message}</div>
          </div>
          <button
            type="button"
            className={styles.closeButton}
            onClick={() => removeToast(toast.id)}
            aria-label="Закрыть уведомление"
          >
            <X size={16} />
          </button>
        </div>
      ))}
    </div>
  );
};
