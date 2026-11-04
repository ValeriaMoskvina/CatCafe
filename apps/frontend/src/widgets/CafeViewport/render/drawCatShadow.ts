export function drawCatShadow(
  ctx: CanvasRenderingContext2D,
  cx: number,
  cy: number
): void {
  ctx.save();
  ctx.beginPath();
  ctx.ellipse(cx, cy + 14, 16, 7, 0, 0, Math.PI * 2);
  ctx.fillStyle = 'rgba(70, 55, 42, 0.18)';
  ctx.fill();
  ctx.restore();
}
