import React, { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { Header, CafeViewport, CatInspector, PlayerHUD } from '@widgets';
import { CreateCatModal } from '@features/create-cat';
import { useCatStore, catApi, CatDto } from '@entities/cat';
import { startSignalR } from '@shared/api/signalr';
import styles from './CafePage.module.css';

const fallbackSeedCats: CatDto[] = [
  {
    id: 'cat-barsik',
    ownerId: 'user-demo',
    name: 'Барсик',
    gender: 'Male',
    breed: 'British',
    coatColor: 'Orange',
    character: 'Normal',
    state: { health: 100, hunger: 25, happiness: 95 },
    movement: {
      movementVersion: 1,
      action: 'Walk',
      startPosition: { x: 10, y: 10 },
      targetPosition: { x: 45, y: 50 },
      speed: 3.5,
      startedAt: Date.now() - 3000,
    },
    isAlive: true,
  },
  {
    id: 'cat-luna',
    ownerId: 'user-demo',
    name: 'Луна',
    gender: 'Female',
    breed: 'Siamese',
    coatColor: 'Siamese',
    character: 'Friendly',
    state: { health: 90, hunger: 40, happiness: 85 },
    movement: {
      movementVersion: 1,
      action: 'Pet',
      startPosition: { x: 65, y: 65 },
      targetPosition: { x: 65, y: 65 },
      speed: 0,
      startedAt: Date.now() - 10000,
    },
    isAlive: true,
  },
  {
    id: 'cat-ryzhik',
    ownerId: 'user-other',
    name: 'Рыжик',
    gender: 'Male',
    breed: 'Yard',
    coatColor: 'Orange',
    character: 'Normal',
    state: { health: 100, hunger: 15, happiness: 80 },
    movement: {
      movementVersion: 1,
      action: 'Lick',
      startPosition: { x: 25, y: 75 },
      targetPosition: { x: 25, y: 75 },
      speed: 0,
      startedAt: Date.now() - 20000,
    },
    isAlive: true,
  },
];

export const CafePage: React.FC = () => {
  const navigate = useNavigate();
  const { cats, setCats, selectedCatId } = useCatStore();
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);

  useEffect(() => {
    let isMounted = true;

    async function initCafe() {
      try {
        const fetchedCats = await catApi.getCats();
        if (isMounted && fetchedCats && fetchedCats.length > 0) {
          setCats(fetchedCats);
        } else if (isMounted && Object.keys(cats).length === 0) {
          setCats(fallbackSeedCats);
        }
      } catch {
        if (isMounted && Object.keys(cats).length === 0) {
          setCats(fallbackSeedCats);
        }
      }

      startSignalR();
    }

    initCafe();

    return () => {
      isMounted = false;
    };
  }, []);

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
