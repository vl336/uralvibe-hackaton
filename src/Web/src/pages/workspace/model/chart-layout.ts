export type ChartLayout = { chartOrder: string[]; fullWidthChartIds: string[] };
export type ChartSlot = 'wide' | 'left' | 'right' | 'single';
export type Placement = 'left' | 'right' | 'before' | 'after' | 'swap';

export function hasLayoutChanged(saved: ChartLayout, current: ChartLayout): boolean {
  return saved.chartOrder.length !== current.chartOrder.length
    || saved.chartOrder.some((id, index) => id !== current.chartOrder[index])
    || saved.fullWidthChartIds.length !== current.fullWidthChartIds.length
    || saved.fullWidthChartIds.some((id) => !current.fullWidthChartIds.includes(id));
}

function splitRows({ chartOrder, fullWidthChartIds }: ChartLayout): string[][] {
  const rows: string[][] = [];
  for (const id of chartOrder) {
    const last = rows.at(-1);
    if (last?.length === 1 && !fullWidthChartIds.includes(last[0]) && !fullWidthChartIds.includes(id)) {
      last.push(id);
    } else {
      rows.push([id]);
    }
  }
  return rows;
}

export function chartSlots(layout: ChartLayout): Map<string, ChartSlot> {
  const slots = new Map<string, ChartSlot>();
  for (const [first, second] of splitRows(layout)) {
    if (second) {
      slots.set(first, 'left');
      slots.set(second, 'right');
    } else {
      slots.set(first, layout.fullWidthChartIds.includes(first) ? 'wide' : 'single');
    }
  }
  return slots;
}

export function placeChart(layout: ChartLayout, id: string, target: string, placement: Placement): ChartLayout {
  if (id === target) return layout;
  const rows = splitRows(layout);
  const source = rows.find((row) => row.includes(id));
  const destination = rows.find((row) => row.includes(target));
  if (!source || !destination) return layout;

  if (placement === 'swap' || (destination.length === 2 && (placement === 'left' || placement === 'right'))) {
    const swap = (key: string) => key === id ? target : key === target ? id : key;
    return { chartOrder: layout.chartOrder.map(swap), fullWidthChartIds: layout.fullWidthChartIds.map(swap) };
  }

  const wide = new Set(layout.fullWidthChartIds);
  source.splice(source.indexOf(id), 1);
  if (source.length) wide.add(source[0]);
  if (placement === 'before' || placement === 'after') {
    wide.add(id);
    rows.splice(rows.indexOf(destination) + (placement === 'after' ? 1 : 0), 0, [id]);
  } else {
    wide.delete(id);
    wide.delete(target);
    destination.splice(placement === 'left' ? 0 : 1, 0, id);
  }
  const chartOrder = rows.flat();
  return { chartOrder, fullWidthChartIds: chartOrder.filter((key) => wide.has(key)) };
}

export function resizeChart(layout: ChartLayout, id: string): ChartLayout {
  const wide = new Set(layout.fullWidthChartIds);
  if (!wide.delete(id)) {
    const row = splitRows(layout).find((items) => items.includes(id));
    for (const item of row ?? []) wide.add(item);
  }
  return { chartOrder: layout.chartOrder, fullWidthChartIds: [...wide] };
}
