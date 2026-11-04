import { CatDto } from '@entities/cat';
import { getActionIcon } from './palette';
import { roundRect } from './canvasUtils';

export function drawCatBadge(
  ctx: CanvasRenderingContext2D,
  cx: number,
  cy: number,
  cat: CatDto
): void {
  ctx.save();

  const actionIcon = getActionIcon(cat.movement.action, cat.isAlive && cat.state.health > 0);
  const label = `${actionIcon} ${cat.name}`;

  ctx.font = `600 11px 'Manrope', sans-serif`;
  const textMetrics = ctx.measureText(label);
  const badgeWidth = textMetrics.width + 16;
  const badgeHeight = 20;
  const badgeX = cx - badgeWidth / 2;
  const badgeY = cy - 36;

  ctx.fillStyle = 'rgba(34, 26, 20, 0.82)';
  roundRect(ctx, badgeX, badgeY, badgeWidth, badgeHeight, 10);
  ctx.fill();

  ctx.beginPath();
  ctx.moveTo(cx - 4, badgeY + badgeHeight);
  ctx.lineTo(cx + 4, badgeY + badgeHeight);
  ctx.lineTo(cx, badgeY + badgeHeight + 4);
  ctx.closePath();
  ctx.fill();

  ctx.fillStyle = '#FFFFFF';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText(label, cx, badgeY + badgeHeight / 2);

  ctx.restore();
}
