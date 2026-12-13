import { useEffect, useRef, useState } from 'react';
import type { DashboardWidget } from '@/entities/dashboard';
import { Button } from '@/shared/ui/button/Button';
import { columns } from '../../model/layout';
import styles from './WidgetPosition.module.css';

type Props = {
  widget: DashboardWidget;
  onApply: (next: DashboardWidget) => void;
  onClose: () => void;
};

export function WidgetPosition({ widget, onApply, onClose }: Props) {
  const dialog = useRef<HTMLDialogElement>(null);
  const [width, setWidth] = useState(String(widget.w));
  const [start, setStart] = useState(String(widget.x + 1));
  const last = columns + 1 - Number(width);

  useEffect(() => { dialog.current?.showModal(); }, []);

  return <dialog ref={dialog} onClose={onClose} className={styles.dialog} aria-label="Размер и положение">
    <h2>Размер и положение</h2>
    <p>{widget.title}</p>
    <form onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      onApply({ ...widget, x: Number(start) - 1, y: Number(data.get('row')) - 1, w: Number(width), h: Number(data.get('height')) });
      dialog.current?.close();
    }}>
      <label>Ширина в колонках
        <input required type="number" min={2} max={columns} value={width} onChange={event => {
          const value = event.target.valueAsNumber;
          setWidth(event.target.value);
          if (value >= 2 && value <= columns && Number(start) + value > columns + 1) setStart(String(columns + 1 - value));
        }} />
      </label>
      <label>Высота в рядах
        <input required name="height" type="number" min={2} max={24} defaultValue={widget.h} />
      </label>
      <label>Начальная колонка
        <input required type="number" min={1} max={last} value={start} onChange={event => setStart(event.target.value)} />
      </label>
      <label>Начальный ряд
        <input required name="row" type="number" min={1} defaultValue={widget.y + 1} />
      </label>
      <footer>
        <Button type="button" size="compact" variant="secondary" onClick={() => dialog.current?.close()}>Отмена</Button>
        <Button type="submit" size="compact">Применить</Button>
      </footer>
    </form>
  </dialog>;
}
