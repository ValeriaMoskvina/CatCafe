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
  const [cooldowns, setCooldowns] = useState<Record<string, number>>({});

  useEffect(() => {
    const hasActiveCooldown = Object.values(cooldowns).some((cd) => cd > 0);
    if (!hasActiveCooldown) return;

    const interval = setInterval(() => {
      setCooldowns((prev) => {
        let changed = false;
        const next: Record<string, number> = {};
        for (const [id, cd] of Object.entries(prev)) {
          if (cd > 0) {
            next[id] = cd - 1;
            changed = true;
          } else {
            next[id] = 0;
          }
        }
        return changed ? next : prev;
      });
    }, 1000);

    return () => clearInterval(interval);
  }, [cooldowns]);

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

  const cooldownRemaining = selectedCat ? (cooldowns[selectedCat.id] || 0) : 0;
  const isAlive = selectedCat.isAlive && selectedCat.state.health > 0;
  const canFeed = isAlive && selectedCat.state.hunger >= APP_CONFIG.FEED_HUNGER_THRESHOLD && !isFeeding && cooldownRemaining === 0;
  const canPet = isAlive && cooldownRemaining === 0 && !isPetting;

  const handleFeed = async () => {
    if (!canFeed) return;
    setIsFeeding(true);
    try {
      await catApi.feedCat(selectedCat.id);
      addEffect(selectedCat.id, 'food');
      setCooldowns((prev) => ({ ...prev, [selectedCat.id]: APP_CONFIG.INTERACTION_COOLDOWN_SECONDS }));
      showToast({
        type: 'success',
        title: 'Ням-ням!',
        message: `${selectedCat.name} с аппетитом кушает корм.`,
      });
    } catch (err) {
      console.error('Cat interaction failed:', err);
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
      setCooldowns((prev) => ({ ...prev, [selectedCat.id]: APP_CONFIG.INTERACTION_COOLDOWN_SECONDS }));
      showToast({
        type: 'success',
        title: 'Мур-р-р!',
        message: `${selectedCat.name} ластится и довольно мурлычет.`,
      });
    } catch (err) {
      console.error('Cat interaction failed:', err);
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
            {cooldownRemaining > 0 ? `Кулдаун ${cooldownRemaining}с` : 'Погладить'}
          </Button>
          {cooldownRemaining > 0 && (
            <div className={styles.progressWrapper}>
              <ProgressBar
                value={(cooldownRemaining / APP_CONFIG.INTERACTION_COOLDOWN_SECONDS) * 100}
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
      ) : cooldownRemaining > 0 ? (
        <span className={styles.hint}>Кот отдыхает после взаимодействия ({cooldownRemaining}с)</span>
      ) : null}
    </div>
  );
};
