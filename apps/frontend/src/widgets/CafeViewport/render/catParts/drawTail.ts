export function drawTail(
  ctx: CanvasRenderingContext2D,
  color: string,
  nowMs: number
): void {
  ctx.save();
  ctx.beginPath();
  const tailWag = Math.sin(nowMs / 300) * 4;
  ctx.moveTo(-14, 8);
  ctx.quadraticCurveTo(-24 + tailWag, -4, -18, -14);
  ctx.strokeStyle = color;
  ctx.lineWidth = 5;
  ctx.lineCap = 'round';
  ctx.stroke();
  ctx.restore();
}
