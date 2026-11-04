export function drawSelectionRing(
  ctx: CanvasRenderingContext2D,
  cx: number,
  cy: number,
  nowMs: number
): void {
  ctx.save();
  const pulse = Math.sin(nowMs / 200) * 3;
  const radius = 24 + pulse;

  ctx.beginPath();
  ctx.arc(cx, cy + 10, radius, 0, Math.PI * 2);
  ctx.strokeStyle = 'rgba(153, 71, 3, 0.85)';
  ctx.lineWidth = 3;
  ctx.shadowColor = 'rgba(217, 119, 54, 0.8)';
  ctx.shadowBlur = 10;
  ctx.stroke();

  ctx.beginPath();
  ctx.arc(cx, cy + 10, radius - 2, 0, Math.PI * 2);
  ctx.fillStyle = 'rgba(255, 219, 201, 0.35)';
  ctx.fill();

  ctx.restore();
}

export function drawHoverRing(
  ctx: CanvasRenderingContext2D,
  cx: number,
  cy: number
): void {
  ctx.save();
  ctx.beginPath();
  ctx.arc(cx, cy + 10, 22, 0, Math.PI * 2);
  ctx.strokeStyle = 'rgba(136, 115, 103, 0.5)';
  ctx.lineWidth = 2;
  ctx.setLineDash([4, 4]);
  ctx.stroke();
  ctx.restore();
}
