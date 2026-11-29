import React, { useState } from 'react';
import { Modal, Input, Button, useToastStore } from '@shared/ui';
import { Breed, CoatColor, Character, Gender, CatSprite, catApi, useCatStore } from '@entities/cat';
import { BREED_OPTIONS, COAT_COLOR_OPTIONS, CHARACTER_OPTIONS } from '@shared/config';
import { Plus } from 'lucide-react';
import styles from './CreateCatModal.module.css';

export interface CreateCatModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSuccess?: () => void;
}

const getColorDotClass = (color: string) => {
  switch (color) {
    case 'Orange':
      return styles.colorDotOrange;
    case 'Black':
      return styles.colorDotBlack;
    case 'White':
      return styles.colorDotWhite;
    case 'Grey':
      return styles.colorDotGrey;
    case 'Siamese':
      return styles.colorDotSiamese;
    case 'Calico':
    default:
      return styles.colorDotCalico;
  }
};

export const CreateCatModal: React.FC<CreateCatModalProps> = ({
  isOpen,
  onClose,
  onSuccess,
}) => {
  const upsertCat = useCatStore((state) => state.upsertCat);
  const selectCat = useCatStore((state) => state.selectCat);
  const showToast = useToastStore((state) => state.showToast);

  const [name, setName] = useState('');
  const [gender, setGender] = useState<Gender>('Male');
  const [breed, setBreed] = useState<Breed>('British');
  const [coatColor, setCoatColor] = useState<CoatColor>('Orange');
  const [character, setCharacter] = useState<Character>('Normal');
  const [nameError, setNameError] = useState<string | undefined>();
  const [isLoading, setIsLoading] = useState(false);

  const handleReset = () => {
    setName('');
    setGender('Male');
    setBreed('British');
    setCoatColor('Orange');
    setCharacter('Normal');
    setNameError(undefined);
  };

  const handleClose = () => {
    handleReset();
    onClose();
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const trimmedName = name.trim();
    if (!trimmedName) {
      setNameError('Введите имя котика');
      return;
    }
    if (trimmedName.length < 2 || trimmedName.length > 20) {
      setNameError('Имя должно содержать от 2 до 20 символов');
      return;
    }

    setNameError(undefined);
    setIsLoading(true);

    try {
      const newCat = await catApi.createCat({
        name: trimmedName,
        gender,
        breed,
        coatColor,
        character,
      });

      upsertCat(newCat);
      selectCat(newCat.id);

      showToast({
        type: 'success',
        title: 'Котик поселился в кафе!',
        message: `${newCat.name} появился у входа в кафе (10, 10).`,
      });

      handleClose();
      onSuccess?.();
    } catch (err) {
      console.error('Create cat request failed:', err);
    } finally {
      setIsLoading(false);
    }
  };

  const selectedBreedOption = BREED_OPTIONS.find((b) => b.value === breed);
  const selectedColorOption = COAT_COLOR_OPTIONS.find((c) => c.value === coatColor);
  const selectedCharacterOption = CHARACTER_OPTIONS.find((ch) => ch.value === character);

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      title="Завести нового котика"
      subtitle="Мастерская создания питомца • Тёплый угол"
      footer={
        <>
          <Button variant="ghost" onClick={handleClose} disabled={isLoading}>
            Отмена
          </Button>
          <Button
            variant="primary"
            onClick={handleSubmit}
            isLoading={isLoading}
            leftIcon={<Plus size={16} />}
          >
            Приютить в кафе
          </Button>
        </>
      }
    >
      <form className={styles.form} onSubmit={handleSubmit} noValidate>
        <div className={styles.previewContainer}>
          <div className={styles.previewStage}>
            <div className={styles.previewStageBadge}>
              <span className={styles.previewStageDot} />
              <span>Предпросмотр</span>
            </div>
            <div className={styles.previewSpriteBox}>
              <CatSprite
                breed={breed}
                coatColor={coatColor}
                action="Stand"
                width={110}
                height={85}
              />
            </div>
          </div>

          <div className={styles.previewInfoCard}>
            <div className={styles.previewHeaderRow}>
              <span className={styles.previewCatName}>
                {name.trim() || 'Без имени...'}
              </span>
              <span className={styles.previewStatusBadge}>
                Готов к заселению
              </span>
            </div>

            <div className={styles.previewBadgesRow}>
              <span className={styles.previewPillBadge}>
                <span className={gender === 'Male' ? styles.previewGenderMale : styles.previewGenderFemale}>
                  {gender === 'Male' ? '♂ Кот' : '♀ Кошка'}
                </span>
              </span>
              <span className={styles.previewPillBadge}>
                {selectedBreedOption?.label || breed}
              </span>
              <span className={styles.previewPillBadge}>
                {selectedColorOption?.label || coatColor}
              </span>
              <span className={styles.previewPillBadge}>
                {selectedCharacterOption?.label || character}
              </span>
            </div>
          </div>
        </div>

        <Input
          label="Имя котика"
          placeholder="Например: Барсик, Луна, Персик..."
          value={name}
          onChange={(e) => setName(e.target.value)}
          error={nameError}
          disabled={isLoading}
          maxLength={20}
          required
        />

        <div className={styles.section}>
          <label className={styles.sectionLabel}>Пол питомца</label>
          <div className={styles.segmentedControl}>
            <button
              type="button"
              className={`${styles.segmentBtn} ${gender === 'Male' ? styles.segmentBtnActive : ''}`}
              onClick={() => setGender('Male')}
            >
              <span>♂ Кот (мальчик)</span>
            </button>
            <button
              type="button"
              className={`${styles.segmentBtn} ${gender === 'Female' ? styles.segmentBtnActive : ''}`}
              onClick={() => setGender('Female')}
            >
              <span>♀ Кошка (девочка)</span>
            </button>
          </div>
        </div>

        <div className={styles.section}>
          <label className={styles.sectionLabel}>Порода</label>
          <div className={styles.segmentedControlBreeds}>
            {BREED_OPTIONS.map((opt) => (
              <button
                key={opt.value}
                type="button"
                className={`${styles.segmentBtn} ${breed === opt.value ? styles.segmentBtnActive : ''}`}
                onClick={() => setBreed(opt.value)}
                title={opt.description}
              >
                <span>{opt.label}</span>
              </button>
            ))}
          </div>
        </div>

        <div className={styles.section}>
          <label className={styles.sectionLabel}>Окрас</label>
          <div className={styles.gridSelect}>
            {COAT_COLOR_OPTIONS.map((opt) => (
              <button
                key={opt.value}
                type="button"
                className={`${styles.colorSwatchBtn} ${coatColor === opt.value ? styles.colorSwatchBtnActive : ''}`}
                onClick={() => setCoatColor(opt.value)}
              >
                <span className={`${styles.colorDot} ${getColorDotClass(opt.value)}`} />
                <span>{opt.label}</span>
              </button>
            ))}
          </div>
        </div>

        <div className={styles.section}>
          <label className={styles.sectionLabel}>Характер</label>
          <div className={styles.characterOptions}>
            {CHARACTER_OPTIONS.map((opt) => (
              <button
                key={opt.value}
                type="button"
                className={`${styles.characterCard} ${character === opt.value ? styles.characterCardActive : ''}`}
                onClick={() => setCharacter(opt.value)}
              >
                <div className={styles.characterInfo}>
                  <span className={styles.characterLabel}>{opt.label}</span>
                  <span className={styles.characterDesc}>{opt.description}</span>
                </div>
              </button>
            ))}
          </div>
        </div>
      </form>
    </Modal>
  );
};
