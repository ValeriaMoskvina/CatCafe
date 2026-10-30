import React from 'react';
import { Breed, CoatColor, CatAction } from '../../model/types';
import styles from './CatSprite.module.css';

export interface CatSpriteProps {
  breed?: Breed;
  coatColor?: CoatColor;
  action?: CatAction;
  isFacingLeft?: boolean;
  isAlive?: boolean;
  width?: number;
  height?: number;
  className?: string;
}

const getCoatFill = (color?: CoatColor): string => {
  switch (color) {
    case 'Black':
      return '#262322';
    case 'White':
      return '#FDFCFA';
    case 'Orange':
      return '#D97736';
    case 'Grey':
      return '#8C857B';
    case 'Siamese':
      return '#F4ECE1';
    case 'Calico':
      return '#FDFCFA';
    default:
      return '#C47844';
  }
};

export const CatSprite: React.FC<CatSpriteProps> = ({
  breed = 'British',
  coatColor = 'Orange',
  action = 'Stand',
  isFacingLeft = false,
  isAlive = true,
  width = 64,
  height = 48,
  className,
}) => {
  const coatFill = getCoatFill(coatColor);

  // If cats are in 'Fight' action: render dust cloud with cartoon sparks as specified in TZ section 5
  if (action === 'Fight' && isAlive) {
    return (
      <div className={`${styles.spriteWrapper} ${styles.dustCloud} ${className || ''}`}>
        <svg width={width} height={height} viewBox="0 0 100 80" aria-label="Дерущиеся коты в облаке пыли">
          <circle cx="30" cy="50" r="22" fill="#EADFD0" opacity="0.9" />
          <circle cx="50" cy="40" r="26" fill="#D5C5B2" opacity="0.95" />
          <circle cx="70" cy="50" r="20" fill="#EADFD0" opacity="0.9" />
          <circle cx="40" cy="60" r="18" fill="#CBB7A0" opacity="0.95" />
          <circle cx="62" cy="62" r="16" fill="#D5C5B2" opacity="0.95" />

          <path d="M 20 25 L 32 30 L 26 18 Z" fill="#F59E0B" />
          <path d="M 75 20 L 82 32 L 68 28 Z" fill="#EF4444" />
          <path d="M 45 15 L 55 12 L 50 24 Z" fill="#FBBF24" />
          <line x1="28" y1="42" x2="38" y2="48" stroke="#3D271D" strokeWidth="2" strokeLinecap="round" />
          <line x1="60" y1="36" x2="72" y2="44" stroke="#3D271D" strokeWidth="2" strokeLinecap="round" />
          <text x="50" y="52" fontSize="16" fontWeight="bold" fill="#7F1D1D" textAnchor="middle">💥</text>
        </svg>
      </div>
    );
  }

  const wrapperClasses = [
    styles.spriteWrapper,
    isFacingLeft ? styles.flipped : '',
    !isAlive ? styles.dead : '',
    className || '',
  ]
    .filter(Boolean)
    .join(' ');

  return (
    <div className={wrapperClasses} role="img" aria-label={`${breed} ${coatColor} кот`}>
      {!isAlive && <div className={styles.halo} />}
      <svg width={width} height={height} viewBox="0 0 120 90">
        {/* Tail */}
        <path
          d={action === 'Walk' ? 'M 95 55 C 115 40, 115 20, 105 15' : 'M 95 60 C 112 55, 116 35, 106 30'}
          fill="none"
          stroke={coatColor === 'Siamese' ? '#4B3930' : coatFill}
          strokeWidth="6"
          strokeLinecap="round"
        />

        {/* Body */}
        <ellipse cx="65" cy="58" rx="34" ry="20" fill={coatFill} stroke="#3D271D" strokeWidth="1.2" />

        {/* Calico / Tuxedo Patches */}
        {coatColor === 'Calico' && (
          <>
            <path d="M 52 46 Q 66 42 72 54 Q 64 62 52 46 Z" fill="#D97736" />
            <path d="M 74 52 Q 86 50 82 64 Q 74 68 74 52 Z" fill="#3D3028" />
          </>
        )}
        {coatColor === 'Black' && (
          <ellipse cx="60" cy="64" rx="14" ry="10" fill="#FFFFFF" opacity="0.9" />
        )}

        {/* Legs */}
        <path d="M 44 68 L 40 84" stroke={coatFill} strokeWidth="5" strokeLinecap="round" />
        <path d="M 54 69 L 52 83" stroke={coatFill} strokeWidth="5" strokeLinecap="round" />
        <path d="M 76 68 L 74 84" stroke={coatFill} strokeWidth="5" strokeLinecap="round" />
        <path d="M 86 68 L 88 83" stroke={coatFill} strokeWidth="5" strokeLinecap="round" />

        {/* Head */}
        <circle cx="36" cy="46" r="17" fill={coatFill} stroke="#3D271D" strokeWidth="1.2" />

        {/* Siamese Mask */}
        {coatColor === 'Siamese' && (
          <ellipse cx="34" cy="48" rx="10" ry="8" fill="#4B3930" />
        )}

        {/* Ears */}
        {breed === 'Sphynx' ? (
          <>
            <polygon points="26,35 18,15 32,26" fill={coatFill} stroke="#3D271D" strokeWidth="1" />
            <polygon points="40,26 50,15 44,35" fill={coatFill} stroke="#3D271D" strokeWidth="1" />
          </>
        ) : (
          <>
            <polygon points="26,38 22,22 34,30" fill={coatFill} stroke="#3D271D" strokeWidth="1" />
            <polygon points="38,30 48,22 46,38" fill={coatFill} stroke="#3D271D" strokeWidth="1" />
          </>
        )}

        {/* Eyes */}
        {!isAlive ? (
          <>
            <text x="28" y="48" fontSize="8" fill="#3D271D" fontWeight="bold">✕</text>
            <text x="38" y="48" fontSize="8" fill="#3D271D" fontWeight="bold">✕</text>
          </>
        ) : action === 'Pet' || action === 'Eat' ? (
          <>
            <path d="M 27 46 Q 31 50 35 46" fill="none" stroke="#3D271D" strokeWidth="1.8" strokeLinecap="round" />
            <path d="M 37 46 Q 41 50 45 46" fill="none" stroke="#3D271D" strokeWidth="1.8" strokeLinecap="round" />
          </>
        ) : (
          <>
            <circle cx="31" cy="46" r="3" fill={coatColor === 'Siamese' ? '#3B82F6' : '#84CC16'} />
            <circle cx="31" cy="46" r="1.8" fill="#0F172A" />
            <circle cx="41" cy="46" r="3" fill={coatColor === 'Siamese' ? '#3B82F6' : '#84CC16'} />
            <circle cx="41" cy="46" r="1.8" fill="#0F172A" />
          </>
        )}

        {/* Nose & Whiskers */}
        <polygon points="35,51 37,51 36,53" fill="#F4AFB4" />
        <line x1="26" y1="52" x2="16" y2="50" stroke="#7A685A" strokeWidth="0.8" />
        <line x1="26" y1="54" x2="16" y2="55" stroke="#7A685A" strokeWidth="0.8" />
        <line x1="46" y1="52" x2="56" y2="50" stroke="#7A685A" strokeWidth="0.8" />
        <line x1="46" y1="54" x2="56" y2="55" stroke="#7A685A" strokeWidth="0.8" />
      </svg>
    </div>
  );
};
