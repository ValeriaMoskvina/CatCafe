import React, { useState } from 'react';
import { Input, Button, useToastStore } from '@shared/ui';
import { authApi, useUserStore } from '@entities/user';
import { UserPlus, Eye, EyeOff, Sparkles } from 'lucide-react';
import styles from './RegisterForm.module.css';

export interface RegisterFormProps {
  onSwitchToLogin?: () => void;
  onSuccess?: () => void;
}

export const RegisterForm: React.FC<RegisterFormProps> = ({
  onSwitchToLogin,
  onSuccess,
}) => {
  const setSession = useUserStore((state) => state.setSession);
  const showToast = useToastStore((state) => state.showToast);

  const [username, setUsername] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [errors, setErrors] = useState<{
    username?: string;
    email?: string;
    password?: string;
    confirmPassword?: string;
  }>({});

  const validate = (): boolean => {
    const newErrors: typeof errors = {};

    if (!username.trim()) {
      newErrors.username = 'Введите имя пользователя';
    } else if (username.trim().length < 2) {
      newErrors.username = 'Имя должно содержать не менее 2 символов';
    }

    if (!email.trim()) {
      newErrors.email = 'Введите email';
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      newErrors.email = 'Некорректный адрес электронной почты';
    }

    if (!password) {
      newErrors.password = 'Придумайте пароль';
    } else if (password.length < 6) {
      newErrors.password = 'Пароль должен содержать от 6 символов';
    }

    if (password !== confirmPassword) {
      newErrors.confirmPassword = 'Пароли не совпадают';
    }

    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!validate()) return;

    setIsLoading(true);
    try {
      const response = await authApi.register({
        username: username.trim(),
        email: email.trim(),
        password,
      });
      setSession(response);
      showToast({
        type: 'success',
        title: 'Регистрация завершена',
        message: `Добро пожаловать в кафе, смотритель ${response.username}!`,
      });
      onSuccess?.();
    } catch (err) {
      console.error('Register request failed:', err);
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className={styles.formCard}>
      <div className={styles.brandHeader}>
        <div className={styles.iconBox}>
          <Sparkles size={24} />
        </div>
        <div className={styles.brandTitles}>
          <span className={styles.brandName}>Тёплый угол</span>
          <span className={styles.brandSubtitle}>Реестр смотрителей</span>
        </div>
      </div>

      <div className={styles.textSection}>
        <h2 className={styles.title}>Создать аккаунт</h2>
        <p className={styles.subtitle}>
          Заведи профиль смотрителя, чтобы поселить своего первого питомца в общую комнату котокафе.
        </p>
      </div>

      <form className={styles.form} onSubmit={handleSubmit} noValidate>
        <Input
          label="Имя смотрителя"
          type="text"
          placeholder="Например: Алёна Смирнова"
          value={username}
          onChange={(e) => setUsername(e.target.value)}
          error={errors.username}
          disabled={isLoading}
        />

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
          hint="От 6 символов"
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

        <Input
          label="Подтверждение пароля"
          type={showPassword ? 'text' : 'password'}
          placeholder="••••••••••••"
          value={confirmPassword}
          onChange={(e) => setConfirmPassword(e.target.value)}
          error={errors.confirmPassword}
          disabled={isLoading}
        />

        <Button
          type="submit"
          variant="secondary"
          size="lg"
          fullWidth
          isLoading={isLoading}
          leftIcon={<UserPlus size={18} />}
        >
          Зарегистрироваться
        </Button>
      </form>

      {onSwitchToLogin && (
        <div className={styles.footerLinks}>
          <button
            type="button"
            className={styles.switchLink}
            onClick={onSwitchToLogin}
          >
            Уже есть аккаунт? Войти
          </button>
          <span className={styles.footnote}>
            После регистрации вы сразу перейдёте в зал котокафе
          </span>
        </div>
      )}
    </div>
  );
};
