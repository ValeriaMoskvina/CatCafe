export function drawPaws(
  ctx: CanvasRenderingContext2D,
  color: string
): void {
  ctx.fillStyle = color;
  ctx.beginPath();
  ctx.ellipse(-8, 16, 4, 3, 0, 0, Math.PI * 2);
  ctx.ellipse(8, 16, 4, 3, 0, 0, Math.PI * 2);
  ctx.fill();
}
