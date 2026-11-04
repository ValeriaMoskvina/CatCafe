export function drawSunlightOverlay(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number
): void {
  ctx.save();
  const sunGrad = ctx.createLinearGradient(0, 0, width * 0.7, height);
  sunGrad.addColorStop(0, 'rgba(255, 249, 229, 0.18)');
  sunGrad.addColorStop(0.4, 'rgba(255, 244, 209, 0.08)');
  sunGrad.addColorStop(1, 'transparent');

  ctx.fillStyle = sunGrad;
  ctx.beginPath();
  ctx.moveTo(width * 0.1, 0);
  ctx.lineTo(width * 0.5, 0);
  ctx.lineTo(width * 0.9, height);
  ctx.lineTo(width * 0.4, height);
  ctx.closePath();
  ctx.fill();
  ctx.restore();
}
