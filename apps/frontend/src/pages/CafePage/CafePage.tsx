import React, { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { Header, CafeViewport, CatInspector, PlayerHUD } from '@widgets';
import { CreateCatModal } from '@features/create-cat';
import { useCatStore, catApi } from '@entities/cat';
import { startSignalR } from '@shared/api/signalr';
import styles from './CafePage.module.css';

export const CafePage: React.FC = () => {
  const navigate = useNavigate();
  const { setCats, selectedCatId } = useCatStore();
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);

  useEffect(() => {
    let isMounted = true;

    async function initCafe() {
      try {
        const fetchedCats = await catApi.getCats();
        if (isMounted && fetchedCats) {
          setCats(fetchedCats);
        }
      } catch (err) {
        console.error('Failed to fetch initial cats:', err);
      }

      startSignalR();
    }

    initCafe();

    return () => {
      isMounted = false;
    };
  }, [setCats]);

  const handleTabChange = (tab: 'cafe' | 'all-cats' | 'my-cats' | 'about') => {
    if (tab === 'cafe') return;
    navigate(`/${tab}`);
  };

  return (
    <div className={styles.pageContainer}>
      <Header
        activeTab="cafe"
        onTabChange={handleTabChange}
        onOpenAuth={() => navigate('/login')}
      />

      <main className={styles.mainLayout}>
        <div className={styles.viewportContainer}>
          <CafeViewport />
        </div>

        {selectedCatId && (
          <div className={styles.inspectorFloatingWrapper}>
            <CatInspector />
          </div>
        )}

        <div className={styles.hudContainer}>
          <PlayerHUD onCreateCatClick={() => setIsCreateModalOpen(true)} />
        </div>
      </main>

      <CreateCatModal
        isOpen={isCreateModalOpen}
        onClose={() => setIsCreateModalOpen(false)}
      />
    </div>
  );
};
