import { roundRect } from './canvasUtils';

export function drawRoomZones(
  ctx: CanvasRenderingContext2D,
  width: number,
  height: number,
  toX: (vx: number, w: number) => number,
  toY: (vy: number, h: number) => number
): void {
  ctx.save();

  const matX = toX(10, width);
  const matY = toY(10, height);
  const matW = width * 0.14;
  const matH = height * 0.09;

  ctx.fillStyle = '#DBC1B4';
  ctx.shadowColor = 'rgba(70, 55, 42, 0.15)';
  ctx.shadowBlur = 8;
  ctx.shadowOffsetY = 3;

  roundRect(ctx, matX - matW / 2, matY - matH / 2, matW, matH, 8);
  ctx.fill();

  ctx.shadowColor = 'transparent';
  ctx.strokeStyle = '#BCA193';
  ctx.lineWidth = 2;
  roundRect(ctx, matX - matW / 2 + 2, matY - matH / 2 + 2, matW - 4, matH - 4, 6);
  ctx.stroke();

  ctx.fillStyle = '#554339';
  ctx.font = `600 ${Math.max(9, Math.floor(width * 0.016))}px 'Manrope', sans-serif`;
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText('🚪 ВХОД', matX, matY);

  const rugX = toX(50, width);
  const rugY = toY(70, height);
  const rugRadiusX = width * 0.28;
  const rugRadiusY = height * 0.16;

  ctx.save();
  ctx.beginPath();
  ctx.ellipse(rugX, rugY, rugRadiusX, rugRadiusY, 0, 0, Math.PI * 2);
  ctx.fillStyle = '#D6EBD9';
  ctx.shadowColor = 'rgba(70, 55, 42, 0.1)';
  ctx.shadowBlur = 12;
  ctx.shadowOffsetY = 4;
  ctx.fill();

  ctx.shadowColor = 'transparent';
  ctx.beginPath();
  ctx.ellipse(rugX, rugY, rugRadiusX - 10, rugRadiusY - 8, 0, 0, Math.PI * 2);
  ctx.strokeStyle = '#B3DCBA';
  ctx.lineWidth = 3;
  ctx.stroke();
  ctx.restore();

  const bowlAreaX = toX(50, width);
  const bowlAreaY = toY(50, height);
  const bowlRadius = Math.max(8, width * 0.022);

  ctx.fillStyle = '#F2E5D5';
  roundRect(ctx, bowlAreaX - bowlRadius * 2.8, bowlAreaY - bowlRadius * 1.5, bowlRadius * 5.6, bowlRadius * 3, 10);
  ctx.fill();
  ctx.strokeStyle = '#DCC8B3';
  ctx.lineWidth = 1.5;
  ctx.stroke();

  const bowl1X = bowlAreaX - bowlRadius * 1.3;
  ctx.beginPath();
  ctx.arc(bowl1X, bowlAreaY, bowlRadius, 0, Math.PI * 2);
  ctx.fillStyle = '#D97736';
  ctx.fill();
  ctx.beginPath();
  ctx.arc(bowl1X, bowlAreaY, bowlRadius * 0.75, 0, Math.PI * 2);
  ctx.fillStyle = '#6E3A08';
  ctx.fill();

  const bowl2X = bowlAreaX + bowlRadius * 1.3;
  ctx.beginPath();
  ctx.arc(bowl2X, bowlAreaY, bowlRadius, 0, Math.PI * 2);
  ctx.fillStyle = '#A3CFEE';
  ctx.fill();
  ctx.beginPath();
  ctx.arc(bowl2X, bowlAreaY, bowlRadius * 0.75, 0, Math.PI * 2);
  ctx.fillStyle = '#5A9ED3';
  ctx.fill();

  ctx.fillStyle = '#887367';
  ctx.font = `600 ${Math.max(8, Math.floor(width * 0.014))}px 'Manrope', sans-serif`;
  ctx.textAlign = 'center';
  ctx.fillText('🍲 Кормушка', bowlAreaX, bowlAreaY + bowlRadius * 2.2);

  const postX = toX(85, width);
  const postY = toY(25, height);
  const postW = width * 0.04;
  const postH = height * 0.12;

  ctx.fillStyle = '#CBB299';
  roundRect(ctx, postX - postW * 1.5, postY + postH / 2 - 6, postW * 3, 12, 4);
  ctx.fill();

  ctx.fillStyle = '#D8C6B1';
  roundRect(ctx, postX - postW / 2, postY - postH / 2, postW, postH, 4);
  ctx.fill();

  ctx.fillStyle = '#994703';
  roundRect(ctx, postX - postW * 1.6, postY - postH / 2 - 8, postW * 3.2, 10, 5);
  ctx.fill();

  ctx.restore();
}
