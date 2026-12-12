import { useState, type RefObject } from 'react';
import { Button } from '../../button/Button';
import styles from './ChartPngExport.module.css';

type Props = {
  target: RefObject<HTMLDivElement | null>;
  title: string;
};

function isChartContent(node: HTMLElement) {
  return !(node instanceof Element && node.matches('[data-png-exclude], .recharts-tooltip-wrapper'));
}

export function ChartPngExport({ target, title }: Props) {
  const [status, setStatus] = useState<'idle' | 'exporting' | 'error'>('idle');

  async function exportPng() {
    const chart = target.current;
    if (!chart || status === 'exporting') return;

    setStatus('exporting');
    try {
      if (!chart.querySelector('svg.recharts-surface')) throw new Error('График ещё не отрисован.');
      const { toPng } = await import('html-to-image');
      const dataUrl = await toPng(chart, {
        backgroundColor: getComputedStyle(chart).getPropertyValue('--chart-surface').trim(),
        filter: isChartContent,
        pixelRatio: 2,
      });
      if (!dataUrl.startsWith('data:image/png;base64,')) throw new Error('Пустое изображение графика.');

      const name = title.replace(/[^\p{L}\p{N}._-]+/gu, ' ').trim().slice(0, 100).trimEnd();
      const link = document.createElement('a');
      link.href = dataUrl;
      link.download = name ? `metron-${name}.png` : 'metron-график.png';
      link.click();
      setStatus('idle');
    } catch {
      setStatus('error');
    }
  }

  return (
    <div className={styles.actions} data-png-exclude="">
      <Button size="compact" variant="secondary" disabled={status === 'exporting'} onClick={() => void exportPng()}>
        {status === 'exporting' ? 'Готовим PNG…' : 'Экспорт в PNG'}
      </Button>
      {status === 'error' && <span role="alert">Не удалось сохранить график. Попробуйте ещё раз.</span>}
    </div>
  );
}
