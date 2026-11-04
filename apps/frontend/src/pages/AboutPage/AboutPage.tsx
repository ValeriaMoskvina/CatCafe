import React from 'react';
import { useNavigate } from 'react-router-dom';
import { Header } from '@widgets';
import { Cat, Heart, Utensils, Shield, Sparkles } from 'lucide-react';
import styles from './AboutPage.module.css';

export const AboutPage: React.FC = () => {
  const navigate = useNavigate();

  const handleTabChange = (tab: 'cafe' | 'all-cats' | 'my-cats' | 'about') => {
    if (tab === 'about') return;
    navigate(tab === 'cafe' ? '/' : `/${tab}`);
  };

  return (
    <div className={styles.pageContainer}>
      <Header
        activeTab="about"
        onTabChange={handleTabChange}
        onOpenAuth={() => navigate('/login')}
      />

      <main className={styles.contentWrapper}>
        <section className={styles.heroHeader}>
          <div className={styles.brandBadge}>
            <Cat size={14} />
            <span>Уютная философия</span>
          </div>
          <h1 className={styles.mainTitle}>О котокафе «Тёплый угол»</h1>
          <p className={styles.subtitle}>
            Виртуальный приют и интерактивное пространство, где каждый смотритель может подарить заботу пушистым обитателям.
          </p>
        </section>

        <section className={styles.cardSection}>
          <h2 className={styles.sectionTitle}>
            <Shield size={20} className={styles.primary}  />
            <span>Правила уюта и заботы</span>
          </h2>

          <div className={styles.rulesList}>
            <div className={styles.ruleItem}>
              <div className={styles.ruleIcon}>
                <Utensils size={18} />
              </div>
              <div className={styles.ruleContent}>
                <span className={styles.ruleTitle}>Кормить вовремя</span>
                <span className={styles.ruleText}>
                  Котики кушают из мисок, когда их показатель голода достигает 10% и выше.
                </span>
              </div>
            </div>

            <div className={styles.ruleItem}>
              <div className={styles.ruleIcon}>
                <Heart size={18} />
              </div>
              <div className={styles.ruleContent}>
                <span className={styles.ruleTitle}>Ласка с перерывами</span>
                <span className={styles.ruleText}>
                  Поглаживание дарит радость, но требует 10 секунд отдыха между ласками.
                </span>
              </div>
            </div>

            <div className={styles.ruleItem}>
              <div className={styles.ruleIcon}>
                <Cat size={18} />
              </div>
              <div className={styles.ruleContent}>
                <span className={styles.ruleTitle}>Лимит смотрителя</span>
                <span className={styles.ruleText}>
                  Каждый гость может взять под личную опеку до 3 уникальных питомцев.
                </span>
              </div>
            </div>

            <div className={styles.ruleItem}>
              <div className={styles.ruleIcon}>
                <Sparkles size={18} />
              </div>
              <div className={styles.ruleContent}>
                <span className={styles.ruleTitle}>Живая комната</span>
                <span className={styles.ruleText}>
                  Движение котиков синхронизируется в реальном времени с 60 FPS плавностью.
                </span>
              </div>
            </div>
          </div>
        </section>

        <section className={styles.cardSection}>
          <h2 className={styles.sectionTitle}>
            <Sparkles size={20} className={styles.primary} />
            <span>Технологии уюта</span>
          </h2>
          <p className={styles.paragraph}>
            Интерьер и поведение питомцев работают на алгоритме Dead Reckoning. Сервер рассчитывает физику и передаёт вектор перемещения, а клиент в браузере интерполирует координаты каждого шага без рывков и задержек.
          </p>
        </section>
      </main>
    </div>
  );
};
