import { useEffect, useEffectEvent, useRef, useState } from 'react';
import type { Overflow } from '../../lib/print-appendix';

const nextFrame = () => new Promise<void>((resolve) => requestAnimationFrame(() => resolve()));

// Масштабируем вместе с легендой, сохраняя исходный SVG и все категории длинных диаграмм.
function fitPlot(body: HTMLElement, plot: HTMLElement) {
  const scale = Math.min(1, body.clientWidth / plot.scrollWidth, body.clientHeight / plot.scrollHeight);
  plot.style.setProperty('--print-scale', String(scale));
  return scale;
}

function needsAppendix(body: HTMLElement) {
  const title = body.previousElementSibling;
  if (title && title.scrollHeight > title.clientHeight) return true;
  const plot = body.querySelector<HTMLElement>('[data-print-plot]');
  if (plot) return fitPlot(body, plot) < 0.65;
  return body.scrollHeight > body.clientHeight || body.scrollWidth > body.clientWidth
    || body.querySelector('[data-preview-only="true"]')
    || Array.from(body.querySelectorAll('th, td')).some((cell) => cell.scrollWidth > cell.clientWidth);
}

// Ширина потока в колонках даёт число листов для текста с реальными шрифтами и переносами.
function textSheets(root: HTMLElement, body: HTMLElement) {
  const content = body.firstElementChild;
  if (body.dataset.kind !== 'text' || !content) return 1;
  const flow = document.createElement('div');
  flow.dataset.printFlow = '';
  flow.append(content.cloneNode(true));
  root.append(flow);
  const sheets = Math.max(1, Math.round(flow.scrollWidth / flow.clientWidth));
  flow.remove();
  return sheets;
}

function prepareGrid(root: HTMLElement): Map<string, Overflow> {
  const continued = new Map<string, Overflow>();
  for (const body of root.querySelectorAll<HTMLElement>('[data-print-body]')) {
    if (!needsAppendix(body)) continue;
    body.dataset.continued = '';

    // Учитываем высоту ссылки на приложение, оставляя в миниатюре только целые строки.
    const plot = body.querySelector<HTMLElement>('[data-print-plot]');
    if (plot) fitPlot(body, plot);
    const bottom = body.getBoundingClientRect().bottom;
    const rows = [...body.querySelectorAll('tr')];
    for (const row of rows.filter((item) => item.getBoundingClientRect().bottom > bottom)) {
      row.hidden = true;
    }
    continued.set(body.dataset.printBody ?? '', {
      sheets: textSheets(root, body),
      visibleRows: body.querySelectorAll('tbody tr:not([hidden])').length,
    });
  }
  return continued;
}

export function useDashboardPrint(title: string, onDone: () => void) {
  const root = useRef<HTMLDivElement>(null);
  const [continued, setContinued] = useState<Map<string, Overflow>>();
  const done = useEffectEvent(onDone);

  useEffect(() => {
    let cancelled = false;
    async function prepare() {
      // Recharts подбирает размеры через ResizeObserver после загрузки шрифтов.
      await document.fonts.ready;
      await nextFrame();
      await nextFrame();
      if (!cancelled && root.current) setContinued(prepareGrid(root.current));
    }
    void prepare();
    return () => { cancelled = true; };
  }, []);

  useEffect(() => {
    if (!continued) return;
    let cancelled = false;
    const originalTitle = document.title;
    const finish = () => {
      document.title = originalTitle;
      done();
    };
    async function print() {
      await document.fonts.ready;
      await nextFrame();
      if (cancelled) return;
      document.title = title;
      window.addEventListener('afterprint', finish, { once: true });
      window.print();
    }
    void print();
    return () => {
      cancelled = true;
      window.removeEventListener('afterprint', finish);
      document.title = originalTitle;
    };
  }, [continued, title]);

  return { root, continued };
}
