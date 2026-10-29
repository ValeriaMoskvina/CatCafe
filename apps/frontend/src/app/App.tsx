import React from 'react';
import styles from './App.module.css';

export const App: React.FC = () => {
  return (
    <main className={styles.container}>
      <section className={styles.card}>
        <div className={styles.brandHeader}>
          <div className={styles.brandIcon}>🐾</div>
          <div className={styles.brandTitles}>
            <h1 className={styles.brandTitle}>Тёплый угол</h1>
            <span className={styles.brandSubtitle}>Виртуальное котокафе • Фаза 1</span>
          </div>
        </div>

        <div className={styles.divider} />

        <div className={styles.statusList}>
          <div className={styles.statusItem}>
            <span className={styles.checkBadge}>✓</span>
            <div className={styles.statusTextGroup}>
              <span className={styles.statusTitle}>Инициализация проекта</span>
              <span className={styles.statusDesc}>
                React 18, TypeScript, Vite, модульная структура FSD
              </span>
            </div>
          </div>

          <div className={styles.statusItem}>
            <span className={styles.checkBadge}>✓</span>
            <div className={styles.statusTextGroup}>
              <span className={styles.statusTitle}>TypeScript & Vite Aliases</span>
              <span className={styles.statusDesc}>
                Настроены алиасы путей: @app, @pages, @widgets, @features, @entities, @shared
              </span>
            </div>
          </div>

          <div className={styles.statusItem}>
            <span className={styles.checkBadge}>✓</span>
            <div className={styles.statusTextGroup}>
              <span className={styles.statusTitle}>Tailwind CSS & Дизайн-токены</span>
              <span className={styles.statusDesc}>
                Сконфигурированы цвета палитры (Primary, Sage, индикаторы HP/Голода/Счастья), шрифты и тени по макетам Stitch
              </span>
            </div>
          </div>
        </div>

        <div className={styles.divider} />

        <div>
          <span className={styles.statusDesc}>Палитра дизайн-системы:</span>
          <div className={styles.palettePreview}>
            <div className={`${styles.swatch} ${styles.swatchPrimary}`}>Primary</div>
            <div className={`${styles.swatch} ${styles.swatchSecondary}`}>Sage</div>
            <div className={`${styles.swatch} ${styles.swatchHealth}`}>HP</div>
            <div className={`${styles.swatch} ${styles.swatchHunger}`}>Голод</div>
            <div className={`${styles.swatch} ${styles.swatchHappiness}`}>Счастье</div>
          </div>
        </div>
      </section>
    </main>
  );
};
