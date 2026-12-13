import { useRef, type KeyboardEvent, type PointerEvent } from 'react';
import styles from './ChatResizeHandle.module.css';

type Props = {
  width: number;
  minWidth: number;
  maxWidth: number;
  onResize: (width: number) => void;
  onResizeEnd: (width: number) => void;
};

const keyboardStep = 24;

export function ChatResizeHandle({ width, minWidth, maxWidth, onResize, onResizeEnd }: Props) {
  const drag = useRef<{ pointerId: number; x: number; startWidth: number; width: number } | null>(null);

  function clampWidth(value: number) {
    return Math.max(minWidth, Math.min(maxWidth, Math.round(value)));
  }

  function startDrag(event: PointerEvent<HTMLDivElement>) {
    if (event.button !== 0 || !event.isPrimary || drag.current) return;
    const handle = event.currentTarget;
    handle.focus({ preventScroll: true });
    handle.setPointerCapture(event.pointerId);
    drag.current = { pointerId: event.pointerId, x: event.clientX, startWidth: width, width };
    event.preventDefault();
  }

  function moveDrag(event: PointerEvent<HTMLDivElement>) {
    const current = drag.current;
    if (current?.pointerId !== event.pointerId) return;
    const next = clampWidth(current.startWidth + current.x - event.clientX);
    if (next === current.width) return;
    current.width = next;
    onResize(next);
  }

  function finishDrag(event: PointerEvent<HTMLDivElement>) {
    const current = drag.current;
    if (current?.pointerId !== event.pointerId) return;
    drag.current = null;
    if (current.width !== current.startWidth) onResizeEnd(current.width);
  }

  function resizeByKey(event: KeyboardEvent<HTMLDivElement>) {
    const step = event.shiftKey ? keyboardStep * 3 : keyboardStep;
    let next: number;
    switch (event.key) {
      case 'ArrowLeft': next = width + step; break;
      case 'ArrowRight': next = width - step; break;
      case 'Home': next = minWidth; break;
      case 'End': next = maxWidth; break;
      default: return;
    }
    event.preventDefault();
    next = clampWidth(next);
    if (next === width) return;
    onResize(next);
    onResizeEnd(next);
  }

  return (
    <div
      className={styles.handle}
      role="separator"
      tabIndex={0}
      aria-label="Ширина чата"
      aria-controls="workspace-chat"
      aria-orientation="vertical"
      aria-valuemin={minWidth}
      aria-valuemax={maxWidth}
      aria-valuenow={width}
      aria-valuetext={`${width} пикселей`}
      onPointerDown={startDrag}
      onPointerMove={moveDrag}
      onLostPointerCapture={finishDrag}
      onKeyDown={resizeByKey}
    />
  );
}
