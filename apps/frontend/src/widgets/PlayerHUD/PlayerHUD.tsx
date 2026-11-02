import React from 'react';
import { useUserStore } from '@entities/user';
import { useCatStore, CatCard } from '@entities/cat';
import { CatActionControls } from '@features/cat-actions';
import { APP_CONFIG } from '@shared/config';
import { Plus, Cat, Sparkles } from 'lucide-react';
import styles from './PlayerHUD.module.css';

export interface PlayerHUDProps {
  onCreateCatClick?: () => void;
}

export const PlayerHUD: React.FC<PlayerHUDProps> = ({ onCreateCatClick }) => {
  const currentUser = useUserStore((state) => state.currentUser);
  const { cats, selectedCatId, selectCat } = useCatStore();

  const allCatsList = Object.values(cats);

  const myCats = currentUser
    ? allCatsList.filter((cat) => cat.ownerId === currentUser.id)
    : allCatsList;

  const currentCount = currentUser ? myCats.length : allCatsList.length;
  const isLimitReached = currentCount >= APP_CONFIG.MAX_CATS_PER_USER;

  return (
    <aside className={styles.hudPanel} aria-label="Панель управления питомцами">
      {/* Header with quota and Create button */}
      <div className={styles.headerSection}>
        <div className={styles.titleRow}>
          <h2 className={styles.panelTitle}>Мои подопечные</h2>
          <div
            className={`${styles.quotaBadge} ${isLimitReached ? styles.quotaBadgeFull : ''}`}
            title={`Лимит: до ${APP_CONFIG.MAX_CATS_PER_USER} котиков на одного смотрителя`}
          >
            <Cat size={14} />
            <span>
              {currentCount} из {APP_CONFIG.MAX_CATS_PER_USER}
            </span>
          </div>
        </div>

        <button
          type="button"
          className={styles.createButton}
          onClick={onCreateCatClick}
          disabled={isLimitReached}
          title={
            isLimitReached
              ? `Вы уже завели максимум котиков (${APP_CONFIG.MAX_CATS_PER_USER})`
              : 'Завести нового котика в кафе'
          }
        >
          <Plus size={18} />
          <span>Завести котика</span>
        </button>
      </div>

      {/* Scrollable list of cats */}
      <div className={styles.contentScrollArea}>
        <div className={styles.sectionGroup}>
          <div className={styles.sectionHeader}>
            <span className={styles.sectionTitle}>
              {currentUser ? 'Ваши котики в зале' : 'Котики в зале'}
            </span>
          </div>

          {myCats.length > 0 ? (
            <div className={styles.catList}>
              {myCats.map((cat) => (
                <CatCard
                  key={cat.id}
                  cat={cat}
                  isSelected={selectedCatId === cat.id}
                  onSelect={() => selectCat(cat.id)}
                />
              ))}
            </div>
          ) : (
            <div className={styles.emptyRoster}>
              <Sparkles size={28} color="#994703" />
              <p className={styles.emptyText}>
                У вас пока нет котиков. Нажмите «Завести котика», чтобы приютить пушистика!
              </p>
            </div>
          )}
        </div>
      </div>

      {/* Selected cat quick actions footer */}
      <div className={styles.footerSection}>
        <CatActionControls />
      </div>
    </aside>
  );
};
