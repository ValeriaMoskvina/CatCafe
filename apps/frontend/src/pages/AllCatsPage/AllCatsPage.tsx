import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Header } from '@widgets';
import { CatCard, useCatStore } from '@entities/cat';
import { Search, Cat as CatIcon } from 'lucide-react';
import styles from './AllCatsPage.module.css';

const breedFilters = [
  { label: 'Все породы', value: 'ALL' },
  { label: 'Британская', value: 'British' },
  { label: 'Сиамская', value: 'Siamese' },
  { label: 'Мейн-кун', value: 'MaineCoon' },
  { label: 'Сфинкс', value: 'Sphynx' },
  { label: 'Дворовая', value: 'Yard' },
];

export const AllCatsPage: React.FC = () => {
  const navigate = useNavigate();
  const { cats, selectCat } = useCatStore();

  const [searchQuery, setSearchQuery] = useState('');
  const [selectedBreed, setSelectedBreed] = useState('ALL');

  const catList = Object.values(cats);

  const filteredCats = catList.filter((cat) => {
    const matchesSearch = cat.name.toLowerCase().includes(searchQuery.toLowerCase());
    const matchesBreed = selectedBreed === 'ALL' || cat.breed === selectedBreed;
    return matchesSearch && matchesBreed;
  });

  const handleSelectCat = (catId: string) => {
    selectCat(catId);
    navigate('/');
  };

  const handleTabChange = (tab: 'cafe' | 'all-cats' | 'my-cats' | 'about') => {
    if (tab === 'all-cats') return;
    navigate(tab === 'cafe' ? '/' : `/${tab}`);
  };

  return (
    <div className={styles.pageContainer}>
      <Header
        activeTab="all-cats"
        onTabChange={handleTabChange}
        onOpenAuth={() => navigate('/login')}
      />

      <main className={styles.contentWrapper}>
        <section className={styles.heroSection}>
          <div className={styles.titleArea}>
            <h1 className={styles.pageTitle}>Все коты кафе</h1>
            <p className={styles.pageSubtitle}>
              В тёплой гостиной сейчас живут и играют {catList.length} пушистых подопечных
            </p>
          </div>

          <div className={styles.filtersBar}>
            <div className={styles.searchBox}>
              <Search size={18} className={styles.searchIcon} />
              <input
                type="text"
                className={styles.searchInput}
                placeholder="Поиск котика по имени..."
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
              />
            </div>

            <div className={styles.chipsList}>
              {breedFilters.map((b) => (
                <button
                  key={b.value}
                  type="button"
                  className={`${styles.chipBtn} ${selectedBreed === b.value ? styles.chipBtnActive : ''}`}
                  onClick={() => setSelectedBreed(b.value)}
                >
                  {b.label}
                </button>
              ))}
            </div>
          </div>
        </section>

        {filteredCats.length > 0 ? (
          <section className={styles.catsGrid}>
            {filteredCats.map((cat) => (
              <CatCard
                key={cat.id}
                cat={cat}
                onSelect={() => handleSelectCat(cat.id)}
              />
            ))}
          </section>
        ) : (
          <div className={styles.emptyState}>
            <CatIcon size={48} color="var(--primary)" />
            <h2 className={styles.emptyTitle}>Котиков не найдено</h2>
            <p className={styles.emptySubtitle}>
              Попробуйте изменить поисковый запрос или выбрать другую породу
            </p>
          </div>
        )}
      </main>
    </div>
  );
};
