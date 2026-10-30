import React, { useState } from 'react';
import {
  Button,
  Input,
  ProgressBar,
  Badge,
  ToastContainer,
  useToastStore,
  Modal,
} from '@shared/ui';
import styles from './App.module.css';

export const App: React.FC = () => {
  const showToast = useToastStore((state) => state.showToast);
  const [testInput, setTestInput] = useState('');
  const [isModalOpen, setIsModalOpen] = useState(false);

  return (
    <main className={styles.container}>
      <section className={styles.card}>
        <div className={styles.brandHeader}>
          <div className={styles.brandIcon}>🐾</div>
          <div className={styles.brandTitles}>
            <h1 className={styles.brandTitle}>Тёплый угол</h1>
            <span className={styles.brandSubtitle}>
              Виртуальное котокафе • Фаза 2: Слой Shared
            </span>
          </div>
        </div>

        <div className={styles.divider} />

        <div className={styles.previewGrid}>
          <div>
            <h2 className={styles.sectionTitle}>Кнопки и уведомления</h2>
            <div className={styles.row}>
              <Button
                variant="primary"
                onClick={() =>
                  showToast({
                    type: 'success',
                    title: 'Успешно',
                    message: 'Компонент Toast и Store работают корректно!',
                  })
                }
              >
                Primary Toast
              </Button>
              <Button
                variant="secondary"
                onClick={() =>
                  showToast({
                    type: 'info',
                    title: 'Информация',
                    message: 'Шалфейный оттенок кнопок по макету Stitch.',
                  })
                }
              >
                Secondary (Sage)
              </Button>
              <Button variant="outline" onClick={() => setIsModalOpen(true)}>
                Открыть Modal
              </Button>
            </div>
          </div>

          <div>
            <h2 className={styles.sectionTitle}>Поле ввода</h2>
            <Input
              label="Имя котика"
              placeholder="Например: Барсик"
              value={testInput}
              onChange={(e) => setTestInput(e.target.value)}
              hint="Проверка Input компонента"
            />
          </div>

          <div>
            <h2 className={styles.sectionTitle}>Статус-бары показателей</h2>
            <div className={styles.row} style={{ flexDirection: 'column', width: '100%' }}>
              <ProgressBar value={88} variant="health" label="Здоровье" showValue />
              <ProgressBar value={45} variant="hunger" label="Голод" showValue />
              <ProgressBar value={95} variant="happiness" label="Настроение" showValue />
            </div>
          </div>

          <div>
            <h2 className={styles.sectionTitle}>Бейджи состояний</h2>
            <div className={styles.row}>
              <Badge variant="sage" withDot>
                Мурлычет
              </Badge>
              <Badge variant="caramel" withDot>
                Кушает
              </Badge>
              <Badge variant="gold" withDot>
                Дремлет
              </Badge>
              <Badge variant="error" withDot>
                Погиб
              </Badge>
              <Badge variant="neutral">В комнате</Badge>
            </div>
          </div>
        </div>
      </section>

      <Modal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        title="Тестовое модальное окно"
        subtitle="Проверка доступности и стилизации Modal (Esc, клик вне окна)"
        footer={
          <Button variant="primary" onClick={() => setIsModalOpen(false)}>
            Понятно
          </Button>
        }
      >
        <p style={{ fontSize: '14px', lineHeight: '1.5', color: 'var(--color-on-surface-variant)' }}>
          Модальное окно построено с семантикой <code>role=&quot;dialog&quot;</code>, поддержкой закрытия
          по клавише <strong>Escape</strong> и клику на размытый фон.
        </p>
      </Modal>

      <ToastContainer />
    </main>
  );
};
