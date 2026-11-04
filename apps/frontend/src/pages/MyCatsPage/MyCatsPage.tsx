import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Header } from '@widgets';
import { CatCard, useCatStore } from '@entities/cat';
import { useUserStore } from '@entities/user';
import { CreateCatModal } from '@features/create-cat';
import { APP_CONFIG } from '@shared/config';
import { Cat, Plus, Sparkles, LogIn } from 'lucide-react';
import styles from './MyCatsPage.module.css';

export const MyCatsPage: React.FC = () => {
  const navigate = useNavigate();
  const { cats, selectCat } = useCatStore();
  const currentUser = useUserStore((state) => state.currentUser);

  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);

  const allCatsList = Object.values(cats);
  const myCats = currentUser
    ? allCatsList.filter((cat) => cat.ownerId === currentUser.id)
    : [];

  const myCatsCount = myCats.length;
  const isLimitReached = myCatsCount >= APP_CONFIG.MAX_CATS_PER_USER;

  const handleSelectCat = (catId: string) => {
    selectCat(catId);
    navigate('/');
  };

  const handleTabChange = (tab: 'cafe' | 'all-cats' | 'my-cats' | 'about') => {
    if (tab === 'my-cats') return;
    navigate(tab === 'cafe' ? '/' : `/${tab}`);
  };

  return (
    <div className={styles.pageContainer}>
      <Header
        activeTab="my-cats"
        onTabChange={handleTabChange}
        onOpenAuth={() => navigate('/login')}
      />

      <main className={styles.contentWrapper}>
        <section className={styles.heroSection}>
          <div className={styles.titleArea}>
            <div className={styles.titleRow}>
              <h1 className={styles.pageTitle}>Мои питомцы</h1>
              {currentUser && (
                <div className={`${styles.quotaBadge} ${isLimitReached ? styles.quotaBadgeFull : ''}`}>
                  <Cat size={14} />
                  <span>
                    {myCatsCount} из {APP_CONFIG.MAX_CATS_PER_USER}
                  </span>
                </div>
              )}
            </div>
            <p className={styles.pageSubtitle}>
              {currentUser
                ? 'Котики, о которых вы заботитесь в тёплой гостиной кафе'
                : 'Войдите в аккаунт, чтобы завести своего первого питомца'}
            </p>
          </div>

          {currentUser && (
            <button
              type="button"
              className={styles.createButton}
              onClick={() => setIsCreateModalOpen(true)}
              disabled={isLimitReached}
              title={isLimitReached ? 'Достигнут лимит (максимум 3 котика)' : 'Завести нового котика'}
            >
              <Plus size={18} />
              <span>Завести котика</span>
            </button>
          )}
        </section>

        {!currentUser ? (
          <div className={styles.authPromptBanner}>
            <Cat size={48} color="var(--primary)" />
            <h2 className={styles.authPromptTitle}>Станьте смотрителем кафе</h2>
            <p className={styles.authPromptText}>
              Зарегистрируйтесь или войдите, чтобы поселить в уютный зал кафе до 3 собственных питомцев и ухаживать за ними.
            </p>
            <button
              type="button"
              className={styles.loginPromptBtn}
              onClick={() => navigate('/login')}
            >
              <LogIn size={18} />
              <span>Войти или зарегистрироваться</span>
            </button>
          </div>
        ) : myCats.length > 0 ? (
          <section className={styles.catsGrid}>
            {myCats.map((cat) => (
              <CatCard
                key={cat.id}
                cat={cat}
                onSelect={() => handleSelectCat(cat.id)}
              />
            ))}
          </section>
        ) : (
          <div className={styles.emptyState}>
            <Sparkles size={48} color="var(--primary)" />
            <h2 className={styles.emptyTitle}>У вас пока нет котиков</h2>
            <p className={styles.emptySubtitle}>
              Приютите первого пушистого друга, нажав кнопку «Завести котика»
            </p>
            <button
              type="button"
              className={styles.createButton}
              onClick={() => setIsCreateModalOpen(true)}
            >
              <Plus size={18} />
              <span>Завести первого котика</span>
            </button>
          </div>
        )}
      </main>

      <CreateCatModal
        isOpen={isCreateModalOpen}
        onClose={() => setIsCreateModalOpen(false)}
      />
    </div>
  );
};
