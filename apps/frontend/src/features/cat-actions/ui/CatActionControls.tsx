import React, { useState, useEffect } from 'react';
import { Button, useToastStore } from '@shared/ui';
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

  // 10s cooldown timer for petting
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
      // Error handled by httpClient toast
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
        title: 'Мур-р-р ❤️',
        message: `${selectedCat.name} жмурится от удовольствия!`,
      });
    } catch {
      // Error handled by httpClient toast
    } finally {
      setIsPetting(false);
    }
  };

  return (
    <div className={styles.container}>
      <div className={styles.titleRow}>
        <span className={styles.title}>Выбран кот:</span>
        <span className={styles.selectedName}>{selectedCat.name}</span>
      </div>

      <div className={styles.buttonGrid}>
        <Button
          variant="primary"
          size="md"
          className={styles.actionButton}
          disabled={!canFeed}
          isLoading={isFeeding}
          onClick={handleFeed}
          leftIcon={<Utensils size={16} />}
        >
          Покормить
        </Button>

        <div>
          <Button
            variant="secondary"
            size="md"
            fullWidth
            className={styles.actionButton}
            disabled={!canPet}
            isLoading={isPetting}
            onClick={handlePet}
            leftIcon={<Heart size={16} />}
          >
            {petCooldownRemaining > 0 ? `Кулдаун ${petCooldownRemaining}с` : 'Погладить'}
          </Button>
          {petCooldownRemaining > 0 && (
            <div className={styles.cooldownProgress}>
              <div
                className={styles.cooldownFill}
                style={{
                  width: `${(petCooldownRemaining / APP_CONFIG.PET_COOLDOWN_SECONDS) * 100}%`,
                }}
              />
            </div>
          )}
        </div>
      </div>

      {!isAlive ? (
        <span className={styles.hint}>Действия недоступны для погибшего питомца</span>
      ) : selectedCat.state.hunger < APP_CONFIG.FEED_HUNGER_THRESHOLD ? (
        <span className={styles.hint}>Кот пока сыт (голод &lt; 10%)</span>
      ) : null}
    </div>
  );
};
