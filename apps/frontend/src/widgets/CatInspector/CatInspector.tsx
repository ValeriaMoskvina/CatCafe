import React from 'react';
import { useCatStore, CatSprite } from '@entities/cat';
import { ProgressBar, Badge } from '@shared/ui';
import { CatActionControls } from '@features/cat-actions';
import { X, Sparkles, MapPin } from 'lucide-react';
import styles from './CatInspector.module.css';

export interface CatInspectorProps {
  onClose?: () => void;
}

export const CatInspector: React.FC<CatInspectorProps> = ({ onClose }) => {
  const { cats, selectedCatId, selectCat } = useCatStore();
  const cat = selectedCatId ? cats[selectedCatId] : null;

  if (!cat) return null;

  const handleClose = () => {
    selectCat(null);
    onClose?.();
  };

  const getBreedLabel = (breed: string): string => {
    switch (breed) {
      case 'British':
        return 'Британская короткошёрстная';
      case 'Siamese':
        return 'Сиамская';
      case 'MaineCoon':
        return 'Мейн-кун';
      case 'Sphynx':
        return 'Сфинкс';
      case 'Yard':
      default:
        return 'Дворовая классическая';
    }
  };

  const getColorLabel = (color: string): string => {
    switch (color) {
      case 'Orange':
        return 'Рыжий';
      case 'Black':
        return 'Чёрный';
      case 'White':
        return 'Белый';
      case 'Grey':
        return 'Серый';
      case 'Siamese':
        return 'Колор-пойнт';
      case 'Calico':
      default:
        return 'Трёхцветный';
    }
  };

  const getCharacterLabel = (char: string): string => {
    switch (char) {
      case 'Friendly':
        return 'Дружелюбный';
      case 'Aggressive':
        return 'Агрессивный';
      case 'Normal':
      default:
        return 'Обычный';
    }
  };

  const getActionBadge = () => {
    if (!cat.isAlive || cat.state.health <= 0) {
      return <Badge variant="error" withDot>Погиб</Badge>;
    }
    switch (cat.movement.action) {
      case 'Walk':
        return <Badge variant="neutral" withDot>Гуляет</Badge>;
      case 'Eat':
        return <Badge variant="caramel" withDot>Кушает корм</Badge>;
      case 'Pet':
        return <Badge variant="sage" withDot>Мурлычет</Badge>;
      case 'Lick':
        return <Badge variant="sage" withDot>Умывается</Badge>;
      case 'Fight':
        return <Badge variant="error" withDot>Стычка</Badge>;
      case 'Stand':
      default:
        return <Badge variant="neutral" withDot>Отдыхает</Badge>;
    }
  };

  return (
    <aside className={styles.inspectorCard} aria-label={`Инспектор котика ${cat.name}`}>
      <div className={styles.headerRow}>
        <div className={styles.nameGroup}>
          <div className={styles.titleWithGender}>
            <h3 className={styles.catName}>{cat.name}</h3>
            <span
              className={cat.gender === 'Male' ? styles.genderMale : styles.genderFemale}
              title={cat.gender === 'Male' ? 'Кот' : 'Кошка'}
            >
              {cat.gender === 'Male' ? '♂' : '♀'}
            </span>
          </div>
          <span className={styles.breedBadge}>{getBreedLabel(cat.breed)}</span>
        </div>

        <button
          type="button"
          className={styles.closeButton}
          onClick={handleClose}
          title="Закрыть инспектор"
        >
          <X size={16} />
        </button>
      </div>

      <div className={styles.spriteContainer}>
        <div className={styles.actionBadgeAbsolute}>
          {getActionBadge()}
        </div>
        <CatSprite
          breed={cat.breed}
          coatColor={cat.coatColor}
          action={cat.movement.action}
          isAlive={cat.isAlive && cat.state.health > 0}
          width={90}
          height={70}
        />
      </div>

      <div className={styles.traitsRow}>
        <span className={styles.traitPill}>
          🎨 Окрас: {getColorLabel(cat.coatColor)}
        </span>
        <span className={styles.traitPill}>
          <Sparkles size={12} /> Характер: {getCharacterLabel(cat.character)}
        </span>
      </div>

      <div className={styles.vitalsSection}>
        <div className={styles.vitalItem}>
          <div className={styles.vitalHeader}>
            <span className={styles.vitalLabel}>Здоровье</span>
            <span className={styles.vitalValue}>{cat.state.health}%</span>
          </div>
          <ProgressBar
            value={cat.state.health}
            variant="health"
            showValue={false}
          />
        </div>

        <div className={styles.vitalItem}>
          <div className={styles.vitalHeader}>
            <span className={styles.vitalLabel}>Сытость</span>
            <span className={styles.vitalValue}>{100 - cat.state.hunger}%</span>
          </div>
          <ProgressBar
            value={100 - cat.state.hunger}
            variant="hunger"
            showValue={false}
          />
        </div>

        <div className={styles.vitalItem}>
          <div className={styles.vitalHeader}>
            <span className={styles.vitalLabel}>Настроение</span>
            <span className={styles.vitalValue}>{cat.state.happiness}%</span>
          </div>
          <ProgressBar
            value={cat.state.happiness}
            variant="happiness"
            showValue={false}
          />
        </div>
      </div>

      <div className={styles.coordsRow}>
        <span className={styles.coordsLabel}>
          <MapPin size={12} /> Позиция в кафе:
        </span>
        <span>
          X: {cat.movement.targetPosition.x.toFixed(1)}, Y: {cat.movement.targetPosition.y.toFixed(1)}
        </span>
      </div>

      <div className={styles.actionsContainer}>
        <CatActionControls />
      </div>
    </aside>
  );
};
