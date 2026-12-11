import React, { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { Header, CafeViewport, CatInspector, PlayerHUD } from '@widgets';
import { CreateCatModal } from '@features/create-cat';
import { useCatStore, catApi } from '@entities/cat';
import { authApi, useUserStore } from '@entities/user';
import { startSignalR, stopSignalR } from '@shared/api/signalr';
import styles from './CafePage.module.css';

export const CafePage: React.FC = () => {
  const navigate = useNavigate();
  const { setCats, setCafeMap, selectedCatId } = useCatStore();
  const { isAuthenticated, setCurrentUser } = useUserStore();
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);

  useEffect(() => {
    let isMounted = true;

    async function initCafe() {
      const [catsResult, mapResult, userResult] = await Promise.allSettled([
        catApi.getCats(),
        catApi.getCafeMap(),
        isAuthenticated ? authApi.getMe() : Promise.resolve(null),
      ]);

      if (!isMounted) return;

      if (catsResult.status === 'fulfilled' && catsResult.value) {
        setCats(catsResult.value);
      } else if (catsResult.status === 'rejected') {
        console.error('Failed to fetch initial cats:', catsResult.reason);
      }

      if (mapResult.status === 'fulfilled' && mapResult.value) {
        setCafeMap(mapResult.value);
      } else if (mapResult.status === 'rejected') {
        console.error('Failed to fetch cafe map:', mapResult.reason);
      }

      if (userResult.status === 'fulfilled' && userResult.value) {
        setCurrentUser(userResult.value);
      } else if (userResult.status === 'rejected') {
        console.error('Failed to fetch current user:', userResult.reason);
      }

      if (isAuthenticated) {
        startSignalR();
      } else {
        stopSignalR();
      }
    }

    initCafe();

    return () => {
      isMounted = false;
    };
  }, [isAuthenticated, setCats, setCafeMap, setCurrentUser]);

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
