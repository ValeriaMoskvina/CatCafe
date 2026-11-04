export function drawNose(
  ctx: CanvasRenderingContext2D
): void {
  ctx.fillStyle = '#E88B98';
  ctx.beginPath();
  ctx.moveTo(11, -3);
  ctx.lineTo(13, -3);
  ctx.lineTo(12, -1);
  ctx.closePath();
  ctx.fill();
}
