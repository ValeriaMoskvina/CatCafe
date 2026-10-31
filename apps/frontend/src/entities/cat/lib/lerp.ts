import { CatMovement } from '../model/types';
import { Vector2D } from '@shared/lib';

/**
 * Calculates current interpolated cat coordinates using Dead Reckoning.
 * Mutates and returns the passed `out` vector to eliminate Garbage Collection allocations in requestAnimationFrame (60 FPS).
 */
export function calculateCurrentCatPosition(
  movement: CatMovement,
  nowMs: number,
  out: Vector2D
): Vector2D {
  if (movement.action !== 'Walk' || movement.speed <= 0) {
    out.x = movement.targetPosition.x;
    out.y = movement.targetPosition.y;
    return out;
  }

  const dx = movement.targetPosition.x - movement.startPosition.x;
  const dy = movement.targetPosition.y - movement.startPosition.y;
  const totalDistance = Math.hypot(dx, dy);

  if (totalDistance === 0) {
    out.x = movement.targetPosition.x;
    out.y = movement.targetPosition.y;
    return out;
  }

  const startedAtMs = typeof movement.startedAt === 'number'
    ? movement.startedAt
    : new Date(movement.startedAt).getTime();

  const elapsedSeconds = Math.max(0, (nowMs - startedAtMs) / 1000);
  const traveledDistance = movement.speed * elapsedSeconds;
  const progress = Math.min(1.0, traveledDistance / totalDistance);

  out.x = movement.startPosition.x + dx * progress;
  out.y = movement.startPosition.y + dy * progress;

  return out;
}

/**
 * Determines whether the cat is facing left based on movement vector.
 */
export function isCatFacingLeft(movement: CatMovement): boolean {
  return movement.targetPosition.x < movement.startPosition.x;
}
