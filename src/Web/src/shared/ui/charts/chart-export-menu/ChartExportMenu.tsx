import { useState, type RefObject } from 'react';
import { downloadResultFile } from '@/shared/lib/download-file/download-result-file';
import { createWorkbook, type ExportCell } from '@/shared/lib/spreadsheet/create-workbook';
import type { WorkbookChart } from '@/shared/lib/spreadsheet/workbook-chart';
import { ActionMenu } from '../../action-menu/ActionMenu';
import styles from './ChartExportMenu.module.css';

type Format = 'png' | 'xlsx';

type Props = {
  target: RefObject<HTMLDivElement | null>;
  title: string;
  chartKind: WorkbookChart['kind'];
  columns: readonly string[];
  rows: readonly ExportCell[][];
};

function isChartContent(node: HTMLElement) {
  return !(node instanceof Element && node.matches('[data-png-exclude], .recharts-tooltip-wrapper'));
}

async function renderPng(chart: HTMLDivElement | null) {
  if (!chart?.querySelector('svg.recharts-surface')) throw new Error('График ещё не отрисован.');
  const { toBlob } = await import('html-to-image');
  const blob = await toBlob(chart, {
    backgroundColor: getComputedStyle(chart).getPropertyValue('--chart-surface').trim(),
    filter: isChartContent,
    pixelRatio: 2,
  });
  if (!blob?.size) throw new Error('Пустое изображение графика.');
  return blob;
}

export function ChartExportMenu({ target, title, chartKind, columns, rows }: Props) {
  const [status, setStatus] = useState<'idle' | 'exporting' | 'error'>('idle');

  async function exportChart(format: Format) {
    if (status === 'exporting') return;

    setStatus('exporting');
    try {
      const name = title.replace(/[^\p{L}\p{N}._-]+/gu, ' ').trim().slice(0, 100).trimEnd();
      const file = format === 'png'
        ? await renderPng(target.current)
        : await createWorkbook(columns, rows, { kind: chartKind, title });
      downloadResultFile(file, `metron-${name || 'график'}.${format}`);
      setStatus('idle');
    } catch {
      setStatus('error');
    }
  }

  return (
    <div className={styles.menu} data-png-exclude="" aria-busy={status === 'exporting'}>
      <ActionMenu
        compact
        align="end"
        label={title ? `Экспорт графика: ${title}` : 'Экспорт графика'}
        items={[
          { id: 'png', label: 'Экспорт в PNG', disabled: status === 'exporting', onSelect: () => void exportChart('png') },
          { id: 'xlsx', label: 'Экспорт в Excel', disabled: status === 'exporting', onSelect: () => void exportChart('xlsx') },
        ]}
      />
      {status === 'error' && <span className={styles.error} role="alert">Не удалось скачать файл. Попробуйте ещё раз.</span>}
    </div>
  );
}
