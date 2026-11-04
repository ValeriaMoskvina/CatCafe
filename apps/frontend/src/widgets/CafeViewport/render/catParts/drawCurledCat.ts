import { CoatPalette } from '../palette';

export function drawCurledCat(
  ctx: CanvasRenderingContext2D,
  coat: CoatPalette
): void {
  ctx.beginPath();
  ctx.ellipse(0, 4, 18, 14, 0, 0, Math.PI * 2);
  ctx.fillStyle = coat.primary;
  ctx.fill();

  ctx.beginPath();
  ctx.arc(10, 2, 10, 0, Math.PI * 2);
  ctx.fillStyle = coat.primary;
  ctx.fill();

  ctx.strokeStyle = '#221A14';
  ctx.lineWidth = 1.5;
  ctx.beginPath();
  ctx.arc(12, 1, 3, Math.PI, 0);
  ctx.stroke();
}
