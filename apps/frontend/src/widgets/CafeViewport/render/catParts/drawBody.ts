import { CoatPalette } from '../palette';

export function drawBody(
  ctx: CanvasRenderingContext2D,
  coat: CoatPalette
): void {
  ctx.beginPath();
  ctx.ellipse(0, 6, 16, 12, 0, 0, Math.PI * 2);
  ctx.fillStyle = coat.primary;
  ctx.fill();

  if (coat.secondary) {
    ctx.beginPath();
    ctx.ellipse(2, 8, 9, 7, 0, 0, Math.PI * 2);
    ctx.fillStyle = coat.secondary;
    ctx.fill();
  }
}
