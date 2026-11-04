export function drawEyes(
  ctx: CanvasRenderingContext2D,
  eyeColor: string
): void {
  ctx.fillStyle = eyeColor;
  ctx.beginPath();
  ctx.arc(7, -7, 2.5, 0, Math.PI * 2);
  ctx.arc(14, -7, 2.5, 0, Math.PI * 2);
  ctx.fill();

  ctx.fillStyle = '#000000';
  ctx.beginPath();
  ctx.arc(8, -7, 1.2, 0, Math.PI * 2);
  ctx.arc(15, -7, 1.2, 0, Math.PI * 2);
  ctx.fill();
}
