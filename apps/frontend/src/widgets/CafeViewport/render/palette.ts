export interface CoatPalette {
  primary: string;
  secondary?: string;
  eyeColor: string;
}

export function getCoatPalette(coatColor: string): CoatPalette {
  switch (coatColor) {
    case 'Orange':
      return { primary: '#E67E22', secondary: '#FAD7A0', eyeColor: '#27AE60' };
    case 'Black':
      return { primary: '#2C2C2C', secondary: '#4D4D4D', eyeColor: '#F1C40F' };
    case 'White':
      return { primary: '#FFFFFF', secondary: '#F0F0F0', eyeColor: '#3498DB' };
    case 'Grey':
      return { primary: '#7F8C8D', secondary: '#BDC3C7', eyeColor: '#2ECC71' };
    case 'Siamese':
      return { primary: '#F4ECE1', secondary: '#5A4638', eyeColor: '#3498DB' };
    case 'Calico':
    default:
      return { primary: '#E67E22', secondary: '#2C2C2C', eyeColor: '#27AE60' };
  }
}

export function getActionIcon(action: string, isAlive: boolean): string {
  if (!isAlive) return '🪦';
  switch (action) {
    case 'Walk':
      return '🐾';
    case 'Eat':
      return '🍽️';
    case 'Pet':
      return '❤️';
    case 'Lick':
      return '✨';
    case 'Fight':
      return '💥';
    case 'Stand':
    default:
      return '😺';
  }
}

export function getCatCountWord(count: number): string {
  const rem10 = count % 10;
  const rem100 = count % 100;
  if (rem100 >= 11 && rem100 <= 19) return 'котиков';
  if (rem10 === 1) return 'котик';
  if (rem10 >= 2 && rem10 <= 4) return 'котика';
  return 'котиков';
}
