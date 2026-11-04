export interface CatEffectItem {
  type: 'hearts' | 'food' | 'dust';
  expiresAt: number;
}

export function drawCatEffects(
  ctx: CanvasRenderingContext2D,
  cx: number,
  cy: number,
  effects: CatEffectItem[],
  nowMs: number
): void {
  if (effects.length === 0) return;

  ctx.save();
  for (let i = 0; i < effects.length; i++) {
    const eff = effects[i];
    const remainingRatio = Math.max(0, (eff.expiresAt - nowMs) / 3000);
    const floatY = (1 - remainingRatio) * 28;

    ctx.globalAlpha = Math.min(1, remainingRatio * 1.5);

    if (eff.type === 'hearts') {
      ctx.font = '16px serif';
      ctx.textAlign = 'center';
      ctx.fillText('💖', cx + (i % 2 === 0 ? -12 : 12), cy - 42 - floatY);
    } else if (eff.type === 'food') {
      ctx.font = '16px serif';
      ctx.textAlign = 'center';
      ctx.fillText('🍗', cx, cy - 42 - floatY);
    } else if (eff.type === 'dust') {
      ctx.font = '16px serif';
      ctx.textAlign = 'center';
      ctx.fillText('💨', cx, cy - 42 - floatY);
    }
  }
  ctx.restore();
}
