export function drawFightDust(
  ctx: CanvasRenderingContext2D,
  nowMs: number
): void {
  ctx.fillStyle = 'rgba(235, 215, 195, 0.7)';
  const angle = (nowMs / 100) % (Math.PI * 2);
  for (let p = 0; p < 4; p++) {
    const px = Math.cos(angle + (p * Math.PI) / 2) * 20;
    const py = Math.sin(angle + (p * Math.PI) / 2) * 14;
    ctx.beginPath();
    ctx.arc(px, py, 9, 0, Math.PI * 2);
    ctx.fill();
  }
}
