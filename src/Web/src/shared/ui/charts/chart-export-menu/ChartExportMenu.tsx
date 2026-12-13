import { useState, type RefObject } from 'react';
import { downloadResultFile } from '@/shared/lib/download-file/download-result-file';
import { createWorkbook, type ExportCell } from '@/shared/lib/spreadsheet/create-workbook';
import type { WorkbookChart } from '@/shared/lib/spreadsheet/workbook-chart';
import { ActionMenu } from '../../action-menu/ActionMenu';
import { getSeriesColor } from '../model/chart-format';
import type { ChartView } from '../model/chart-spec';
import { chartViewLabels } from '../model/chart-views';
import styles from './ChartExportMenu.module.css';

type Format = 'png' | 'xlsx';

type Props = {
  target: RefObject<HTMLDivElement | null>;
  title: string;
  chartKind: WorkbookChart['kind'];
  hideValueAxis?: boolean;
  colorByCategory?: boolean;
  colors?: readonly string[];
  columns: readonly string[];
  rows: readonly ExportCell[][];
  chartViews?: readonly ChartView[];
  onChartViewChange?: (view: ChartView) => void;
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

function readChartStyle(target: HTMLDivElement | null, colors: readonly string[]): WorkbookChart['style'] {
  const styles = getComputedStyle(target ?? document.documentElement);
  const readToken = (token: string) => styles.getPropertyValue(token).trim();
  return {
    background: readToken('--chart-surface'),
    border: readToken('--chart-border'),
    text: readToken('--chart-text'),
    muted: readToken('--chart-muted'),
    grid: readToken('--chart-grid'),
    colors: colors.map((color) => {
      const token = /^var\((--[\w-]+)\)$/.exec(color)?.[1];
      return token ? readToken(token) : color;
    }),
  };
}

export function ChartExportMenu({
  target, title, chartKind, hideValueAxis, colorByCategory, colors, columns, rows, chartViews, onChartViewChange,
}: Props) {
  const [status, setStatus] = useState<'idle' | 'exporting' | 'error'>('idle');
  const typeMenu = chartViews && chartViews.length > 1 && onChartViewChange ? [{
    id: 'chart-type',
    label: 'Тип графика',
    items: chartViews.map((view) => ({
      id: view,
      label: chartViewLabels[view],
      selected: view === chartKind,
      onSelect: () => { if (view !== chartKind) onChartViewChange(view); },
    })),
  }] : [];

  async function exportChart(format: Format) {
    if (status === 'exporting') return;

    setStatus('exporting');
    try {
      const name = title.replace(/[^\p{L}\p{N}._-]+/gu, ' ').trim().slice(0, 100).trimEnd();
      const file = format === 'png'
        ? await renderPng(target.current)
        : await createWorkbook(columns, rows, {
            kind: chartKind,
            title,
            hideValueAxis,
            colorByCategory,
            style: readChartStyle(
              target.current,
              colors ?? Array.from({ length: columns.length - 1 }, (_, index) => getSeriesColor(index)),
            ),
          });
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
        label={title ? `${typeMenu.length ? 'Действия с графиком' : 'Экспорт графика'}: ${title}` : 'Действия с графиком'}
        items={[
          ...typeMenu,
          { id: 'png', label: 'Экспорт в PNG', disabled: status === 'exporting' || rows.length === 0, onSelect: () => void exportChart('png') },
          { id: 'xlsx', label: 'Экспорт в Excel', disabled: status === 'exporting' || rows.length === 0, onSelect: () => void exportChart('xlsx') },
        ]}
      />
      {status === 'error' && <span className={styles.error} role="alert">Не удалось скачать файл. Попробуйте ещё раз.</span>}
    </div>
  );
}
