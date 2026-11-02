export function drawRoomBackground(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number
): void {
  const floorGrad = ctx.createLinearGradient(0, 0, 0, height);
  floorGrad.addColorStop(0, '#F5EDE3');
  floorGrad.addColorStop(0.5, '#ECE0D2');
  floorGrad.addColorStop(1, '#DFD0C0');

  ctx.fillStyle = floorGrad;
  ctx.fillRect(0, 0, width, height);

  ctx.save();
  ctx.strokeStyle = 'rgba(122, 104, 90, 0.12)';
  ctx.lineWidth = 1;

  const tileSize = width / 20;
  for (let x = 0; x <= width; x += tileSize) {
    ctx.beginPath();
    ctx.moveTo(x, 0);
    ctx.lineTo(x, height);
    ctx.stroke();
  }

  for (let y = 0; y <= height; y += tileSize * 1.5) {
    ctx.beginPath();
    ctx.moveTo(0, y);
    ctx.lineTo(width, y);
    ctx.stroke();
  }

  const wallHeight = height * 0.08;
  const wallGrad = ctx.createLinearGradient(0, 0, 0, wallHeight);
  wallGrad.addColorStop(0, '#E4D5C5');
  wallGrad.addColorStop(1, '#D9C7B4');
  ctx.fillStyle = wallGrad;
  ctx.fillRect(0, 0, width, wallHeight);

  ctx.strokeStyle = '#BAA692';
  ctx.lineWidth = 3;
  ctx.beginPath();
  ctx.moveTo(0, wallHeight);
  ctx.lineTo(width, wallHeight);
  ctx.stroke();

  ctx.restore();
}
