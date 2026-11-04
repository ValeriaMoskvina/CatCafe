import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { LoginForm, RegisterForm } from '@features/auth';
import { ArrowLeft, Cat } from 'lucide-react';
import styles from './AuthPage.module.css';

export interface AuthPageProps {
  defaultMode?: 'login' | 'register';
}

export const AuthPage: React.FC<AuthPageProps> = ({ defaultMode = 'login' }) => {
  const navigate = useNavigate();
  const [mode, setMode] = useState<'login' | 'register'>(defaultMode);

  return (
    <div className={styles.pageContainer}>
      <header className={styles.topBar}>
        <button
          type="button"
          className={styles.backLink}
          onClick={() => navigate('/')}
        >
          <ArrowLeft size={16} />
          <span>В кафе</span>
        </button>

        <div className={styles.brandPill}>
          <div className={styles.brandIcon}>
            <Cat size={18} />
          </div>
          <span className={styles.brandTitle}>Тёплый угол</span>
        </div>
      </header>

      <main className={styles.centerContent}>
        <div className={styles.cardWrapper}>
          {mode === 'login' ? (
            <LoginForm
              onSwitchToRegister={() => setMode('register')}
              onSuccess={() => navigate('/')}
            />
          ) : (
            <RegisterForm
              onSwitchToLogin={() => setMode('login')}
              onSuccess={() => navigate('/')}
            />
          )}
        </div>
      </main>
    </div>
  );
};
