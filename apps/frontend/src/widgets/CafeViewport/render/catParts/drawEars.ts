export function drawEars(
  ctx: CanvasRenderingContext2D,
  color: string
): void {
  ctx.fillStyle = color;

  ctx.beginPath();
  ctx.moveTo(3, -14);
  ctx.lineTo(8, -22);
  ctx.lineTo(13, -14);
  ctx.closePath();
  ctx.fill();

  ctx.beginPath();
  ctx.moveTo(11, -13);
  ctx.lineTo(16, -21);
  ctx.lineTo(19, -12);
  ctx.closePath();
  ctx.fill();

  ctx.fillStyle = '#FFC0CB';
  ctx.beginPath();
  ctx.moveTo(5, -14);
  ctx.lineTo(8, -19);
  ctx.lineTo(11, -14);
  ctx.closePath();
  ctx.fill();
}
