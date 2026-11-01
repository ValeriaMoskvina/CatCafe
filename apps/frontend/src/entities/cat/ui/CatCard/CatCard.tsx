import React from 'react';
import { CatDto } from '../../model/types';
import { ProgressBar, Badge } from '@shared/ui';
import { CatSprite } from '../CatSprite/CatSprite';
import { Skull, Heart, Utensils, Sparkles } from 'lucide-react';
import styles from './CatCard.module.css';

export interface CatCardProps {
  cat: CatDto;
  isSelected?: boolean;
  onSelect?: (catId: string) => void;
  className?: string;
}

const getActionBadge = (action: string, isAlive: boolean) => {
  if (!isAlive) {
    return <Badge variant="error" withDot>Погиб</Badge>;
  }

  switch (action) {
    case 'Eat':
      return <Badge variant="caramel" withDot>Кушает</Badge>;
    case 'Pet':
      return <Badge variant="sage" withDot>Мурлычет</Badge>;
    case 'Lick':
      return <Badge variant="sage" withDot>Умывается</Badge>;
    case 'Fight':
      return <Badge variant="error" withDot>Дерётся</Badge>;
    case 'Walk':
      return <Badge variant="neutral" withDot>Гуляет</Badge>;
    case 'Stand':
    default:
      return <Badge variant="neutral" withDot>Отдыхает</Badge>;
  }
};

export const CatCard: React.FC<CatCardProps> = ({
  cat,
  isSelected = false,
  onSelect,
  className,
}) => {
  const isAlive = cat.isAlive && cat.state.health > 0;

  const cardClasses = [
    styles.card,
    isSelected ? styles.cardSelected : '',
    className || '',
  ]
    .filter(Boolean)
    .join(' ');

  const handleCardClick = () => {
    onSelect?.(cat.id);
  };

  return (
    <div
      className={cardClasses}
      onClick={handleCardClick}
      role="button"
      tabIndex={0}
      onKeyDown={(e) => {
        if (e.key === 'Enter' || e.key === ' ') {
          e.preventDefault();
          handleCardClick();
        }
      }}
      aria-label={`Котик ${cat.name}, порода ${cat.breed}`}
    >
      {isSelected && <div className={styles.selectedIndicator} />}

      <div className={styles.header}>
        <div className={styles.spriteContainer}>
          <CatSprite
            breed={cat.breed}
            coatColor={cat.coatColor}
            action={cat.movement.action}
            isAlive={isAlive}
            width={40}
            height={32}
          />
        </div>

        <div className={styles.metaInfo}>
          <div className={styles.titleRow}>
            <span className={styles.catName}>{cat.name}</span>
            {getActionBadge(cat.movement.action, isAlive)}
          </div>
          <span className={styles.breedText}>
            {cat.breed} • {cat.gender === 'Male' ? 'Кот' : 'Кошка'}
          </span>
        </div>
      </div>

      {!isAlive && (
        <div className={styles.deadOverlay}>
          <Skull size={14} />
          <span>Питомца больше нет с нами</span>
        </div>
      )}

      {isAlive && (
        <div className={styles.barsSection}>
          <ProgressBar
            value={cat.state.health}
            variant="health"
            size="sm"
            label={
              <span className={styles.vitalLabel}>
                <Heart size={10} /> Здоровье
              </span>
            }
            showValue
          />

          <ProgressBar
            value={100 - cat.state.hunger}
            variant="hunger"
            size="sm"
            label={
              <span className={styles.vitalLabel}>
                <Utensils size={10} /> Сытость
              </span>
            }
            showValue
          />

          <ProgressBar
            value={cat.state.happiness}
            variant="happiness"
            size="sm"
            label={
              <span className={styles.vitalLabel}>
                <Sparkles size={10} /> Настроение
              </span>
            }
            showValue
          />
        </div>
      )}
    </div>
  );
};
