import React, { useState, useEffect } from 'react';
import { Button, ProgressBar, useToastStore } from '@shared/ui';
import { catApi, useCatStore } from '@entities/cat';
import { APP_CONFIG } from '@shared/config';
import { Utensils, Heart } from 'lucide-react';
import styles from './CatActionControls.module.css';

export const CatActionControls: React.FC = () => {
  const { cats, selectedCatId, addEffect } = useCatStore();
  const showToast = useToastStore((state) => state.showToast);

  const selectedCat = selectedCatId ? cats[selectedCatId] : null;

  const [isFeeding, setIsFeeding] = useState(false);
  const [isPetting, setIsPetting] = useState(false);
  const [petCooldownRemaining, setPetCooldownRemaining] = useState(0);

  useEffect(() => {
    if (petCooldownRemaining <= 0) return;

    const interval = setInterval(() => {
      setPetCooldownRemaining((prev) => Math.max(0, prev - 1));
    }, 1000);

    return () => clearInterval(interval);
  }, [petCooldownRemaining]);

  if (!selectedCat) {
    return (
      <div className={styles.container}>
        <div className={styles.titleRow}>
          <span className={styles.title}>Быстрые действия</span>
        </div>
        <p className={styles.hint}>Выберите кота из списка или на карте для взаимодействия</p>
      </div>
    );
  }

  const isAlive = selectedCat.isAlive && selectedCat.state.health > 0;
  const canFeed = isAlive && selectedCat.state.hunger >= APP_CONFIG.FEED_HUNGER_THRESHOLD && !isFeeding;
  const canPet = isAlive && petCooldownRemaining === 0 && !isPetting;

  const handleFeed = async () => {
    if (!canFeed) return;
    setIsFeeding(true);
    try {
      await catApi.feedCat(selectedCat.id);
      addEffect(selectedCat.id, 'food');
      showToast({
        type: 'success',
        title: 'Ням-ням!',
        message: `${selectedCat.name} с аппетитом кушает корм.`,
      });
    } catch {
    } finally {
      setIsFeeding(false);
    }
  };

  const handlePet = async () => {
    if (!canPet) return;
    setIsPetting(true);
    try {
      await catApi.petCat(selectedCat.id);
      addEffect(selectedCat.id, 'hearts');
      setPetCooldownRemaining(APP_CONFIG.PET_COOLDOWN_SECONDS);
      showToast({
        type: 'success',
        title: 'Мур-р-р!',
        message: `${selectedCat.name} ластится и довольно мурлычет.`,
      });
    } catch {
    } finally {
      setIsPetting(false);
    }
  };

  return (
    <div className={styles.container}>
      <div className={styles.titleRow}>
        <span className={styles.title}>Действия с питомцем</span>
        {selectedCat && (
          <span className={styles.catTarget}>
            {selectedCat.name}
          </span>
        )}
      </div>

      <div className={styles.buttonGrid}>
        <div className={styles.btnCol}>
          <Button
            variant="primary"
            size="sm"
            className={styles.actionButton}
            onClick={handleFeed}
            disabled={!canFeed}
            isLoading={isFeeding}
            leftIcon={<Utensils size={14} />}
          >
            Покормить
          </Button>
        </div>

        <div className={styles.btnCol}>
          <Button
            variant="outline"
            size="sm"
            className={styles.actionButton}
            onClick={handlePet}
            disabled={!canPet}
            isLoading={isPetting}
            leftIcon={<Heart size={14} />}
          >
            {petCooldownRemaining > 0 ? `Кулдаун ${petCooldownRemaining}с` : 'Погладить'}
          </Button>
          {petCooldownRemaining > 0 && (
            <div className={styles.progressWrapper}>
              <ProgressBar
                value={(petCooldownRemaining / APP_CONFIG.PET_COOLDOWN_SECONDS) * 100}
                variant="default"
                size="sm"
              />
            </div>
          )}
        </div>
      </div>

      {!isAlive ? (
        <span className={styles.hint}>Действия недоступны для погибшего питомца</span>
      ) : selectedCat.state.hunger < APP_CONFIG.FEED_HUNGER_THRESHOLD ? (
        <span className={styles.hint}>Кот пока сыт (голод &lt; 10%)</span>
      ) : petCooldownRemaining > 0 ? (
        <span className={styles.hint}>Кот отдыхает после ласки ({petCooldownRemaining}с)</span>
      ) : null}
    </div>
  );
};
