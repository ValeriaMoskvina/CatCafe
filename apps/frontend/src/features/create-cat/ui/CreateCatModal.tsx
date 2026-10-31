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
    } catch {
      // Error is handled by httpClient toast
    } finally {
      setIsLoading(false);
    }
  };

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
            Поселить в кафе
          </Button>
        </>
      }
    >
      <form onSubmit={handleSubmit} className={styles.content}>
        {/* Dynamic Cat Sprite Preview */}
        <div className={styles.previewBox}>
          <span className={styles.previewBadge}>Предпросмотр</span>
          <CatSprite
            breed={breed}
            coatColor={coatColor}
            action="Stand"
            width={120}
            height={90}
          />
        </div>

        {/* Cat Name Input */}
        <Input
          label="Имя котика"
          placeholder="Например: Барсик, Мурка, Зефир"
          value={name}
          onChange={(e) => {
            setName(e.target.value);
            if (nameError) setNameError(undefined);
          }}
          error={nameError}
          hint="От 2 до 20 символов"
          disabled={isLoading}
          autoFocus
        />

        {/* Gender Toggle */}
        <div className={styles.section}>
          <label className={styles.sectionLabel}>Пол</label>
          <div className={styles.segmentedControl}>
            <button
              type="button"
              className={`${styles.segmentBtn} ${gender === 'Male' ? styles.segmentBtnActive : ''}`}
              onClick={() => setGender('Male')}
            >
              <span>Кот (Male)</span>
            </button>
            <button
              type="button"
              className={`${styles.segmentBtn} ${gender === 'Female' ? styles.segmentBtnActive : ''}`}
              onClick={() => setGender('Female')}
            >
              <span>Кошка (Female)</span>
            </button>
          </div>
        </div>

        {/* Breed Selector */}
        <div className={styles.section}>
          <label className={styles.sectionLabel}>Порода</label>
          <div className={styles.segmentedControl} style={{ gridTemplateColumns: 'repeat(5, 1fr)' }}>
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

        {/* Coat Color Swatches */}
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
                <span className={styles.colorDot} style={{ backgroundColor: opt.colorHex }} />
                <span>{opt.label}</span>
              </button>
            ))}
          </div>
        </div>

        {/* Character Options */}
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
                  <span className={styles.characterTitle}>{opt.label}</span>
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
