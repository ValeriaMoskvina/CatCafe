import { CoatPalette } from '../palette';

export function drawHead(
  ctx: CanvasRenderingContext2D,
  coat: CoatPalette
): void {
  ctx.beginPath();
  ctx.arc(8, -6, 11, 0, Math.PI * 2);
  ctx.fillStyle = coat.primary;
  ctx.fill();

  if (coat.secondary) {
    ctx.beginPath();
    ctx.arc(12, -4, 5, 0, Math.PI * 2);
    ctx.fillStyle = coat.secondary;
    ctx.fill();
  }
}
