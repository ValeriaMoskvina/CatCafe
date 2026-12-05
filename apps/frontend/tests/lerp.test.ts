import { describe, expect, it } from 'vitest';
import { calculateCurrentCatPosition, isCatFacingLeft } from '../src/entities/cat/lib/lerp';
import { CatMovement } from '../src/entities/cat/model/types';

const baseMovement: CatMovement = {
  movementVersion: 1,
  action: 'Walk',
  startPosition: { x: 0, y: 0 },
  targetPosition: { x: 10, y: 0 },
  speed: 2,
  startedAt: 1000,
};

describe('lerp', () => {
  it('returns targetPosition when action is not Walk or speed <= 0', () => {
    const out = { x: -1, y: -1 };

    calculateCurrentCatPosition({ ...baseMovement, action: 'Stand' }, 2000, out);
    expect(out).toEqual({ x: 10, y: 0 });

    calculateCurrentCatPosition({ ...baseMovement, speed: 0 }, 2000, out);
    expect(out).toEqual({ x: 10, y: 0 });
  });

  it('returns targetPosition when start and target are equal', () => {
    const out = { x: -1, y: -1 };

    calculateCurrentCatPosition(
      { ...baseMovement, startPosition: { x: 5, y: 7 }, targetPosition: { x: 5, y: 7 } },
      2000,
      out
    );

    expect(out).toEqual({ x: 5, y: 7 });
  });

  it('interpolates position linearly along the path', () => {
    const out = { x: 0, y: 0 };

    // Distance = 10, speed = 2 => 2.5s = 5 units (halfway)
    calculateCurrentCatPosition(baseMovement, 3500, out);
    expect(out.x).toBeCloseTo(5, 5);
    expect(out.y).toBeCloseTo(0, 5);
  });

  it('clamps progress between 0 and 1', () => {
    const out = { x: 0, y: 0 };

    calculateCurrentCatPosition(baseMovement, 500, out);
    expect(out).toEqual({ x: 0, y: 0 });

    calculateCurrentCatPosition(baseMovement, 20000, out);
    expect(out).toEqual({ x: 10, y: 0 });
  });

  it('supports ISO string startedAt', () => {
    const out = { x: 0, y: 0 };
    const startedAt = new Date(1000).toISOString();

    calculateCurrentCatPosition({ ...baseMovement, startedAt }, 3500, out);
    expect(out.x).toBeCloseTo(5, 5);
  });

  it('detects facing direction with isCatFacingLeft', () => {
    expect(isCatFacingLeft({ ...baseMovement, startPosition: { x: 10, y: 0 }, targetPosition: { x: 4, y: 0 } })).toBe(true);
    expect(isCatFacingLeft({ ...baseMovement, startPosition: { x: 4, y: 0 }, targetPosition: { x: 10, y: 0 } })).toBe(false);
    expect(isCatFacingLeft({ ...baseMovement, startPosition: { x: 4, y: 0 }, targetPosition: { x: 4, y: 0 } })).toBe(false);
  });
});
