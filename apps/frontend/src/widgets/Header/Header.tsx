import React from 'react';
import { useSignalRStore, startSignalR, stopSignalR } from '@shared/api/signalr';
import { useUserStore } from '@entities/user';
import { Cat, User, LogOut, LogIn } from 'lucide-react';
import styles from './Header.module.css';

export interface HeaderProps {
  activeTab?: 'cafe' | 'all-cats' | 'my-cats' | 'about';
  onTabChange?: (tab: 'cafe' | 'all-cats' | 'my-cats' | 'about') => void;
  onOpenAuth?: () => void;
}

export const Header: React.FC<HeaderProps> = ({
  activeTab = 'cafe',
  onTabChange,
  onOpenAuth,
}) => {
  const connectionState = useSignalRStore((state) => state.connectionState);
  const { currentUser, isAuthenticated, logout } = useUserStore();

  const handleReconnect = () => {
    if (connectionState === 'disconnected') {
      if (isAuthenticated) {
        startSignalR();
      } else {
        onOpenAuth?.();
      }
    }
  };

  const handleLogout = () => {
    void stopSignalR();
    logout();
  };

  const getStatusText = () => {
    switch (connectionState) {
      case 'connected':
        return 'Подключено';
      case 'reconnecting':
        return 'Переподключение...';
      case 'disconnected':
      default:
        return 'Отключено';
    }
  };

  const getStatusBadgeClass = () => {
    switch (connectionState) {
      case 'connected':
        return `${styles.statusBadge} ${styles.statusBadgeConnected}`;
      case 'reconnecting':
        return `${styles.statusBadge} ${styles.statusBadgeReconnecting}`;
      case 'disconnected':
      default:
        return `${styles.statusBadge} ${styles.statusBadgeDisconnected}`;
    }
  };

  const getPulseDotClass = () => {
    switch (connectionState) {
      case 'connected':
        return `${styles.pulseDot} ${styles.dotConnected}`;
      case 'reconnecting':
        return `${styles.pulseDot} ${styles.dotReconnecting}`;
      case 'disconnected':
      default:
        return `${styles.pulseDot} ${styles.dotDisconnected}`;
    }
  };

  return (
    <header className={styles.header}>
      <div className={styles.inner}>
        <div className={styles.brandGroup} onClick={() => onTabChange?.('cafe')}>
          <div className={styles.brandIcon}>
            <Cat size={22} />
          </div>
          <div className={styles.brandTitles}>
            <span className={styles.brandName}>Тёплый угол</span>
            <span className={styles.brandSubtitle}>Котокафе</span>
          </div>
        </div>

        <nav className={styles.nav}>
          <button
            type="button"
            className={`${styles.navLink} ${activeTab === 'cafe' ? styles.navLinkActive : ''}`}
            onClick={() => onTabChange?.('cafe')}
          >
            Комната кафе
          </button>
          <button
            type="button"
            className={`${styles.navLink} ${activeTab === 'all-cats' ? styles.navLinkActive : ''}`}
            onClick={() => onTabChange?.('all-cats')}
          >
            Все коты
          </button>
          <button
            type="button"
            className={`${styles.navLink} ${activeTab === 'my-cats' ? styles.navLinkActive : ''}`}
            onClick={() => onTabChange?.('my-cats')}
          >
            Мои питомцы
          </button>
          <button
            type="button"
            className={`${styles.navLink} ${activeTab === 'about' ? styles.navLinkActive : ''}`}
            onClick={() => onTabChange?.('about')}
          >
            О проекте
          </button>
        </nav>

        <div className={styles.rightGroup}>
          <div
            className={getStatusBadgeClass()}
            title={connectionState === 'disconnected' ? 'Нажмите, чтобы переподключиться' : undefined}
            onClick={handleReconnect}
          >
            <span className={getPulseDotClass()} />
            <span>{getStatusText()}</span>
          </div>

          <div className={styles.userSection}>
            {currentUser ? (
              <div className={styles.userInfo}>
                <div className={styles.avatar}>
                  <User size={18} />
                </div>
                <span className={styles.userName}>{currentUser.username}</span>
                <button
                  type="button"
                  className={styles.logoutBtn}
                  onClick={handleLogout}
                  title="Выйти из аккаунта"
                >
                  <LogOut size={16} />
                  <span>Выйти</span>
                </button>
              </div>
            ) : (
              <button
                type="button"
                className={styles.loginBtn}
                onClick={onOpenAuth}
              >
                <LogIn size={16} />
                <span>Войти</span>
              </button>
            )}
          </div>
        </div>
      </div>
    </header>
  );
};
