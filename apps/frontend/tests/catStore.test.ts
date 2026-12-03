import { beforeEach, describe, expect, it } from 'vitest';
import { useCatStore } from '../src/entities/cat/model/catStore';
import { CatDto, CatMovement } from '../src/entities/cat/model/types';

const makeCat = (overrides: Partial<CatDto> = {}): CatDto => ({
  id: 'cat-1',
  ownerId: 'user-1',
  name: 'Мурзик',
  gender: 'Male',
  breed: 'British',
  coatColor: 'Grey',
  character: 'Normal',
  state: { health: 100, hunger: 10, happiness: 90 },
  movement: {
    movementVersion: 2,
    action: 'Stand',
    startPosition: { x: 10, y: 10 },
    targetPosition: { x: 10, y: 10 },
    speed: 0,
    startedAt: '2026-01-01T00:00:00Z',
  },
  isAlive: true,
  ...overrides,
});

describe('catStore', () => {
  beforeEach(() => {
    useCatStore.setState({
      cats: {},
      cafeMap: null,
      selectedCatId: null,
      effects: [],
      isLoading: false,
      error: null,
    });
  });

  it('sets and upserts cats', () => {
    const cat1 = makeCat({ id: 'cat-1' });
    const cat2 = makeCat({ id: 'cat-2', name: 'Барсик' });

    useCatStore.getState().setCats([cat1]);
    expect(Object.keys(useCatStore.getState().cats)).toEqual(['cat-1']);

    useCatStore.getState().upsertCat(cat2);
    expect(useCatStore.getState().cats['cat-2']?.name).toBe('Барсик');
  });

  it('ignores stale or equal movementVersion and applies newer movementVersion', () => {
    const cat = makeCat();
    useCatStore.getState().setCats([cat]);

    const staleMovement: CatMovement = {
      ...cat.movement,
      movementVersion: 2,
      action: 'Walk',
      targetPosition: { x: 99, y: 99 },
      speed: 3,
    };
    useCatStore.getState().updateMovement('cat-1', staleMovement);
    expect(useCatStore.getState().cats['cat-1'].movement.action).toBe('Stand');

    const olderMovement: CatMovement = { ...staleMovement, movementVersion: 1 };
    useCatStore.getState().updateMovement('cat-1', olderMovement);
    expect(useCatStore.getState().cats['cat-1'].movement.movementVersion).toBe(2);

    const newerMovement: CatMovement = { ...staleMovement, movementVersion: 3 };
    useCatStore.getState().updateMovement('cat-1', newerMovement);
    expect(useCatStore.getState().cats['cat-1'].movement.movementVersion).toBe(3);
    expect(useCatStore.getState().cats['cat-1'].movement.action).toBe('Walk');
    expect(useCatStore.getState().cats['cat-1'].movement.targetPosition).toEqual({ x: 99, y: 99 });
  });

  it('updates state, action, death status, and cafeMap', () => {
    const cat = makeCat();
    useCatStore.getState().setCats([cat]);

    useCatStore.getState().updateState('cat-1', { hunger: 45 });
    expect(useCatStore.getState().cats['cat-1'].state.hunger).toBe(45);
    expect(useCatStore.getState().cats['cat-1'].state.health).toBe(100);

    useCatStore.getState().setAction('cat-1', 'Pet');
    expect(useCatStore.getState().cats['cat-1'].movement.action).toBe('Pet');

    useCatStore.getState().markDied('cat-1');
    expect(useCatStore.getState().cats['cat-1'].isAlive).toBe(false);
    expect(useCatStore.getState().cats['cat-1'].state.health).toBe(0);

    useCatStore.getState().setCafeMap({ width: 120, height: 80 });
    expect(useCatStore.getState().cafeMap).toEqual({ width: 120, height: 80 });
  });
});
