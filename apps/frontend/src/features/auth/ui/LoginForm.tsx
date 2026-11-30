import React, { useState } from 'react';
import { Input, Button, useToastStore } from '@shared/ui';
import { authApi, useUserStore } from '@entities/user';
import { Cat, Eye, EyeOff, LogIn } from 'lucide-react';
import styles from './LoginForm.module.css';

export interface LoginFormProps {
  onSwitchToRegister?: () => void;
  onSuccess?: () => void;
}

export const LoginForm: React.FC<LoginFormProps> = ({
  onSwitchToRegister,
  onSuccess,
}) => {
  const setSession = useUserStore((state) => state.setSession);
  const showToast = useToastStore((state) => state.showToast);

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({});

  const validate = (): boolean => {
    const newErrors: { email?: string; password?: string } = {};
    if (!email.trim()) {
      newErrors.email = 'Введите адрес электронной почты';
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      newErrors.email = 'Некорректный формат email';
    }

    if (!password) {
      newErrors.password = 'Введите пароль';
    } else if (password.length < 6) {
      newErrors.password = 'Пароль должен содержать не менее 6 символов';
    }

    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!validate()) return;

    setIsLoading(true);
    try {
      const response = await authApi.login({ email, password });
      setSession(response);
      showToast({
        type: 'success',
        title: 'Успешный вход',
        message: `Добро пожаловать в кафе, ${response.username}!`,
      });
      onSuccess?.();
    } catch (err) {
      console.error('Login request failed:', err);
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className={styles.formCard}>
      <div className={styles.brandHeader}>
        <div className={styles.iconBox}>
          <Cat size={24} />
        </div>
        <div className={styles.brandTitles}>
          <span className={styles.brandName}>Тёплый угол</span>
          <span className={styles.brandSubtitle}>Главная смена • Котокафе</span>
        </div>
      </div>

      <div className={styles.textSection}>
        <h2 className={styles.title}>С возвращением!</h2>
        <p className={styles.subtitle}>
          Котики соскучились и ждут вашего прихода в тёплую гостиную.
        </p>
      </div>

      <form className={styles.form} onSubmit={handleSubmit} noValidate>
        <Input
          label="Электронная почта"
          type="email"
          placeholder="smotritel@catcafe.ru"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          error={errors.email}
          disabled={isLoading}
        />

        <Input
          label="Пароль"
          type={showPassword ? 'text' : 'password'}
          placeholder="••••••••••••"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          error={errors.password}
          disabled={isLoading}
          rightElement={
            <button
              type="button"
              className={styles.togglePassBtn}
              onClick={() => setShowPassword((prev) => !prev)}
              aria-label={showPassword ? 'Скрыть пароль' : 'Показать пароль'}
            >
              {showPassword ? <EyeOff size={18} /> : <Eye size={18} />}
            </button>
          }
        />

        <Button
          type="submit"
          variant="primary"
          size="lg"
          fullWidth
          isLoading={isLoading}
          leftIcon={<LogIn size={18} />}
        >
          Войти в аккаунт
        </Button>
      </form>

      {onSwitchToRegister && (
        <div className={styles.footerLinks}>
          <button
            type="button"
            className={styles.switchLink}
            onClick={onSwitchToRegister}
          >
            Нет аккаунта? Зарегистрироваться
          </button>
          <span className={styles.footnote}>
            Переход в главную комнату котокафе
          </span>
        </div>
      )}
    </div>
  );
};
