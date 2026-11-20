export const APP_CONFIG = {
  API_BASE_URL: '/api/v1',
  HUB_URL: '/hubs/cafe',
  MAP_WIDTH: 100,
  MAP_HEIGHT: 100,
  SPAWN_POINT: { x: 10.0, y: 10.0 },
  MAX_CATS_PER_USER: Number(import.meta.env.VITE_MAX_CATS_PER_USER) || 10,
  PET_COOLDOWN_SECONDS: 3,
  INTERACTION_COOLDOWN_SECONDS: 3,
  FEED_HUNGER_THRESHOLD: 10,
} as const;

export const BREED_OPTIONS = [
  { value: 'Yard', label: 'Дворовый', description: 'Неприхотливый и выносливый кот с сильным иммунитетом.' },
  { value: 'British', label: 'Британский', description: 'Степенный, плюшевый аристократ с круглыми щёчками.' },
  { value: 'Sphynx', label: 'Сфинкс', description: 'Тёплый, бесшёрстный и очень ласковый питомец.' },
  { value: 'MaineCoon', label: 'Мейн-кун', description: 'Крупный пушистый великан с рысьими кисточками на ушах.' },
  { value: 'Siamese', label: 'Сиамский', description: 'Грациозный, разговорчивый и преданный любимец.' },
] as const;

export const COAT_COLOR_OPTIONS = [
  { value: 'Black', label: 'Чёрный', colorHex: '#262322' },
  { value: 'White', label: 'Белый', colorHex: '#FDFCFA' },
  { value: 'Orange', label: 'Рыжий', colorHex: '#D97736' },
  { value: 'Grey', label: 'Серый', colorHex: '#8C857B' },
  { value: 'Siamese', label: 'Сиамский поинт', colorHex: '#D9C8B4' },
  { value: 'Calico', label: 'Трёхцветный (Калико)', colorHex: '#E29755' },
] as const;

export const CHARACTER_OPTIONS = [
  {
    value: 'Aggressive',
    label: 'Боевой (Агрессивный)',
    description: 'Часто устраивает потасовки с другими котами, резвый бег, меньше любит ласку.',
  },
  {
    value: 'Normal',
    label: 'Нормик (Спокойный)',
    description: 'Спокойный, дружелюбный, любит размеренный отдых и умывание.',
  },
  {
    value: 'Friendly',
    label: 'Добрый (Ласковый)',
    description: 'Обожает людей и поглаживания, умывает всех встречных котиков.',
  },
] as const;
