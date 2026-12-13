import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';

type Box = Pick<DashboardWidget, 'x' | 'y' | 'w' | 'h'>;
export type Position = Pick<Box, 'x' | 'y'>;

export const columns = 12;
export const rowHeight = 88;
export const gap = 12;

export function dimensions(kind: DashboardSource['kind']) {
  if (kind === 'kpi') return { w: 3, h: 2 };
  return { w: 6, h: kind === 'text' ? 2 : 4 };
}

export function intersects(a: Box, b: Box) {
  return a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;
}

function firstSlot(widgets: DashboardWidget[], w: number, h: number) {
  const edges = new Set([0, ...widgets.map(item => item.y + item.h)]);
  for (const y of [...edges].sort((a, b) => a - b)) {
    for (let x = 0; x <= columns - w; x++) {
      if (!widgets.some(item => intersects(item, { x, y, w, h }))) return { x, y };
    }
  }
  throw new Error('Виджет шире сетки.');
}

// Сдвигаем только те карточки, которые перекрывает изменение. Пустые ячейки сохраняем.
export function place(widgets: DashboardWidget[], target: DashboardWidget) {
  const original = widgets.find(item => item.id === target.id);
  const swap = widgets.find(item => item.id !== target.id && item.x === target.x && item.y === target.y
    && item.w === target.w && item.h === target.h);
  if (swap && original && target.w === original.w && target.h === original.h) {
    return widgets.map(item => {
      if (item === swap) return { ...item, x: original.x, y: original.y };
      return item === original ? target : item;
    });
  }

  const placed = new Map([[target.id, target]]);
  const others = widgets.filter(item => item.id !== target.id).sort((a, b) => a.y - b.y || a.x - b.x);
  for (const item of others) {
    let candidate = item;
    for (const box of [...placed.values()].sort((a, b) => a.y - b.y)) {
      if (intersects(box, candidate)) candidate = { ...candidate, y: box.y + box.h };
    }
    placed.set(item.id, candidate);
  }
  const next = widgets.map(item => placed.get(item.id) ?? item);
  if (!original) next.push(target);
  return next;
}

export function appendWidget(widgets: DashboardWidget[], source: DashboardSource, position?: Position) {
  const { w, h } = dimensions(source.kind);
  return place(widgets, {
    id: crypto.randomUUID(), sourceId: source.id, title: source.title.slice(0, 160),
    w, h, ...(position ?? firstSlot(widgets, w, h)),
  });
}

export function duplicateWidget(widgets: DashboardWidget[], widget: DashboardWidget) {
  const { w, h } = widget;
  return [...widgets, { ...widget, id: crypto.randomUUID(), ...firstSlot(widgets, w, h) }];
}
