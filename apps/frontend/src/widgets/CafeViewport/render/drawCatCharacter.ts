import { CatDto } from '@entities/cat';
import { getCoatPalette } from './palette';
import { drawTail } from './catParts/drawTail';
import { drawBody } from './catParts/drawBody';
import { drawPaws } from './catParts/drawPaws';
import { drawHead } from './catParts/drawHead';
import { drawEars } from './catParts/drawEars';
import { drawEyes } from './catParts/drawEyes';
import { drawNose } from './catParts/drawNose';
import { drawCurledCat } from './catParts/drawCurledCat';
import { drawFightDust } from './catParts/drawFightDust';

export function drawCatCharacter(
  ctx: CanvasRenderingContext2D,
  cx: number,
  cy: number,
  cat: CatDto,
  facingLeft: boolean,
  nowMs: number
): void {
  ctx.save();

  let bobY = 0;
  if (cat.movement.action === 'Walk') {
    bobY = Math.sin(nowMs / 120) * 3;
  }

  ctx.translate(cx, cy + bobY);

  if (facingLeft) {
    ctx.scale(-1, 1);
  }

  if (!cat.isAlive || cat.state.health <= 0) {
    ctx.globalAlpha = 0.55;
  }

  const coat = getCoatPalette(cat.coatColor);

  if (cat.movement.action === 'Lick') {
    drawCurledCat(ctx, coat);
    ctx.restore();
    return;
  }

  drawTail(ctx, coat.primary, nowMs);
  drawBody(ctx, coat);
  drawPaws(ctx, coat.primary);
  drawHead(ctx, coat);
  drawEars(ctx, coat.primary);
  drawEyes(ctx, coat.eyeColor);
  drawNose(ctx);

  if (cat.movement.action === 'Fight' && cat.isAlive && cat.state.health > 0) {
    drawFightDust(ctx, nowMs);
  }

  ctx.restore();
}
