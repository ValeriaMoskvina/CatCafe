import React, { useRef, useEffect, useState, useCallback } from 'react';
import { useCatStore } from '@entities/cat';
import { calculateCurrentCatPosition, isCatFacingLeft } from '@entities/cat/lib/lerp';
import { APP_CONFIG } from '@shared/config';
import { Vector2D } from '@shared/lib';
import { drawRoomBackground } from './render/drawRoomBackground';
import { drawRoomZones } from './render/drawRoomZones';
import { drawSunlightOverlay } from './render/drawSunlightOverlay';
import { drawSelectionRing, drawHoverRing } from './render/drawSelectionRing';
import { drawCatShadow } from './render/drawCatShadow';
import { drawCatCharacter } from './render/drawCatCharacter';
import { drawCatBadge } from './render/drawCatBadge';
import { drawCatEffects } from './render/drawCatEffects';
import { ViewportTopBar } from './ui/ViewportTopBar';
import { ViewportBottomHint } from './ui/ViewportBottomHint';
import { ViewportEmptyState } from './ui/ViewportEmptyState';
import styles from './CafeViewport.module.css';

const tempPos: Vector2D = { x: 0, y: 0 };

export const CafeViewport: React.FC = () => {
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const containerRef = useRef<HTMLDivElement | null>(null);

  const { cats, cafeMap, selectedCatId, selectCat, effects, cleanupExpiredEffects } = useCatStore();
  const mapWidth = cafeMap?.width && cafeMap.width > 0 ? cafeMap.width : APP_CONFIG.MAP_WIDTH;
  const mapHeight = cafeMap?.height && cafeMap.height > 0 ? cafeMap.height : APP_CONFIG.MAP_HEIGHT;

  const [hoveredCatId, setHoveredCatId] = useState<string | null>(null);
  const [showNames, setShowNames] = useState(true);
  const [canvasSize, setCanvasSize] = useState({ width: 800, height: 800 });

  useEffect(() => {
    const container = containerRef.current;
    if (!container) return;

    const updateSize = () => {
      const rect = container.getBoundingClientRect();
      const minDim = Math.min(rect.width, rect.height);
      const size = Math.max(320, Math.floor(minDim > 0 ? minDim : 800));
      setCanvasSize({ width: size, height: size });
    };

    updateSize();

    const resizeObserver = new ResizeObserver(() => {
      updateSize();
    });

    resizeObserver.observe(container);
    return () => resizeObserver.disconnect();
  }, []);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    canvas.style.width = `${canvasSize.width}px`;
    canvas.style.height = `${canvasSize.height}px`;
  }, [canvasSize]);

  const toCanvasX = useCallback(
    (vx: number, width: number) => (vx / mapWidth) * width,
    [mapWidth]
  );
  const toCanvasY = useCallback(
    (vy: number, height: number) => (vy / mapHeight) * height,
    [mapHeight]
  );

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    let animationFrameId: number;

    const render = () => {
      const nowMs = Date.now();
      cleanupExpiredEffects(nowMs);

      const width = canvasSize.width;
      const height = canvasSize.height;

      const dpr = window.devicePixelRatio || 1;
      const targetW = Math.floor(width * dpr);
      const targetH = Math.floor(height * dpr);

      if (canvas.width !== targetW || canvas.height !== targetH) {
        canvas.width = targetW;
        canvas.height = targetH;
      }

      ctx.save();
      ctx.scale(dpr, dpr);
      ctx.clearRect(0, 0, width, height);

      drawRoomBackground(ctx, width, height);
      drawRoomZones(ctx, width, height, toCanvasX, toCanvasY);

      const catList = Object.values(cats);
      catList.sort((a, b) => {
        calculateCurrentCatPosition(a.movement, nowMs, tempPos);
        const yA = tempPos.y;
        calculateCurrentCatPosition(b.movement, nowMs, tempPos);
        const yB = tempPos.y;
        return yA - yB;
      });

      for (let i = 0; i < catList.length; i++) {
        const cat = catList[i];
        calculateCurrentCatPosition(cat.movement, nowMs, tempPos);
        const cx = toCanvasX(tempPos.x, width);
        const cy = toCanvasY(tempPos.y, height);

        const isSelected = selectedCatId === cat.id;
        const isHovered = hoveredCatId === cat.id;
        const facingLeft = isCatFacingLeft(cat.movement);

        if (isSelected) {
          drawSelectionRing(ctx, cx, cy, nowMs);
        } else if (isHovered) {
          drawHoverRing(ctx, cx, cy);
        }

        drawCatShadow(ctx, cx, cy);
        drawCatCharacter(ctx, cx, cy, cat, facingLeft, nowMs);

        const catEffects = effects.filter((e) => e.catId === cat.id);
        drawCatEffects(ctx, cx, cy, catEffects, nowMs);

        if (showNames) {
          drawCatBadge(ctx, cx, cy, cat);
        }
      }

      drawSunlightOverlay(ctx, width, height);
      ctx.restore();

      animationFrameId = requestAnimationFrame(render);
    };

    animationFrameId = requestAnimationFrame(render);
    return () => cancelAnimationFrame(animationFrameId);
  }, [
    canvasSize,
    cats,
    selectedCatId,
    hoveredCatId,
    showNames,
    effects,
    cleanupExpiredEffects,
    toCanvasX,
    toCanvasY,
  ]);

  const handlePointerMove = (e: React.PointerEvent<HTMLCanvasElement>) => {
    const canvas = canvasRef.current;
    if (!canvas) return;

    const rect = canvas.getBoundingClientRect();
    if (rect.width === 0 || rect.height === 0) return;

    const mx = e.clientX - rect.left;
    const my = e.clientY - rect.top;

    const vx = (mx / rect.width) * 100;
    const vy = (my / rect.height) * 100;

    const nowMs = Date.now();
    let foundCatId: string | null = null;
    let minDistance = 8.5;

    const catList = Object.values(cats);
    for (let i = 0; i < catList.length; i++) {
      const cat = catList[i];
      calculateCurrentCatPosition(cat.movement, nowMs, tempPos);
      const dist = Math.hypot(tempPos.x - vx, (tempPos.y + 0.75) - vy);
      if (dist < minDistance) {
        minDistance = dist;
        foundCatId = cat.id;
      }
    }

    setHoveredCatId(foundCatId);
  };

  const handlePointerDown = (e: React.PointerEvent<HTMLCanvasElement>) => {
    const canvas = canvasRef.current;
    if (!canvas) return;

    const rect = canvas.getBoundingClientRect();
    if (rect.width === 0 || rect.height === 0) return;

    const mx = e.clientX - rect.left;
    const my = e.clientY - rect.top;

    const vx = (mx / rect.width) * 100;
    const vy = (my / rect.height) * 100;

    const nowMs = Date.now();
    let clickedCatId: string | null = null;
    let minDistance = 8.5;

    const catList = Object.values(cats);
    for (let i = 0; i < catList.length; i++) {
      const cat = catList[i];
      calculateCurrentCatPosition(cat.movement, nowMs, tempPos);
      const dist = Math.hypot(tempPos.x - vx, (tempPos.y + 0.75) - vy);
      if (dist < minDistance) {
        minDistance = dist;
        clickedCatId = cat.id;
      }
    }

    selectCat(clickedCatId);
  };

  const handlePointerLeave = () => {
    setHoveredCatId(null);
  };

  const activeCatsCount = Object.values(cats).length;

  return (
    <div className={styles.viewportContainer} ref={containerRef}>
      <ViewportTopBar
        catCount={activeCatsCount}
        showNames={showNames}
        onToggleNames={() => setShowNames(!showNames)}
      />

      <div className={styles.canvasWrapper}>
        <canvas
          ref={canvasRef}
          className={`${styles.canvas} ${hoveredCatId ? styles.canvasClickable : ''}`}
          onPointerMove={handlePointerMove}
          onPointerDown={handlePointerDown}
          onPointerLeave={handlePointerLeave}
        />

        {activeCatsCount === 0 && <ViewportEmptyState />}
      </div>

      <ViewportBottomHint />
    </div>
  );
};
