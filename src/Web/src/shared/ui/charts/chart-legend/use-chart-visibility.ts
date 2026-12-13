import { useCallback, useState } from 'react';

export function useChartVisibility() {
  const [hidden, setHidden] = useState<ReadonlySet<string>>(() => new Set());
  const isVisible = useCallback((id: string) => !hidden.has(id), [hidden]);

  function toggle(id: string) {
    setHidden((previous) => {
      const next = new Set(previous);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  return { isVisible, toggle };
}

export type ChartVisibility = ReturnType<typeof useChartVisibility>;
