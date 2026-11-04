export interface Vector2D {
  x: number;
  y: number;
}

export function clamp(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, value));
}

export function distance(p1: Vector2D, p2: Vector2D): number {
  return Math.hypot(p2.x - p1.x, p2.y - p1.y);
}
