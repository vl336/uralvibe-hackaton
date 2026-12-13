import { useRef, useState, type PointerEvent } from 'react';
import type { ChartSlot } from '../../model/chart-layout';
import styles from './ChartResizeHandle.module.css';

type Props = {
  slot: ChartSlot;
  title: string;
  onResize: () => void;
};

export function ChartResizeHandle({ slot, title, onResize }: Props) {
  const start = useRef<number | null>(null);
  const [preview, setPreview] = useState(false);
  const action = slot === 'wide' ? 'В полширины' : 'На всю ширину';

  function startResize(event: PointerEvent<HTMLButtonElement>) {
    if (!event.isPrimary || event.button !== 0) return;
    event.currentTarget.setPointerCapture(event.pointerId);
    start.current = event.clientX;
  }

  function shouldResize(event: PointerEvent<HTMLButtonElement>) {
    if (start.current === null || !event.currentTarget.hasPointerCapture(event.pointerId)) return false;
    const delta = event.clientX - start.current;
    return slot === 'wide' || slot === 'right' ? delta < -32 : delta > 32;
  }

  function reset() {
    start.current = null;
    setPreview(false);
  }

  return (
    <button
      type="button"
      className={styles.corner}
      data-preview={preview}
      data-slot={slot}
      aria-label={`${action} — ${title}`}
      title={`Потяните за угол или нажмите. ${action}`}
      onPointerDown={startResize}
      onPointerMove={(event) => setPreview(shouldResize(event))}
      onLostPointerCapture={reset}
      onPointerUp={(event) => {
        if (shouldResize(event) || (start.current !== null && Math.abs(event.clientX - start.current) < 5)) onResize();
        reset();
      }}
      onClick={(event) => { if (event.detail === 0) onResize(); }}
      onKeyDown={(event) => { if (event.key === 'Escape') reset(); }}
    >
      <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor"
        strokeWidth="1.5" strokeLinecap="round" aria-hidden="true">
        <path d="M3 13 13 3M9 13l4-4" />
      </svg>
    </button>
  );
}
