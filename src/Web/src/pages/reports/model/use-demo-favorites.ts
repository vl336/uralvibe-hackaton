import { useEffect, useState } from 'react';
import { demoReports, initialDemoFavorites } from './demo-reports';

const storageKey = 'metron.demo-report-favorites';
const reportIds = new Set(demoReports.map(({ id }) => id));

function readFavorites(): ReadonlySet<string> {
  try {
    const stored = localStorage.getItem(storageKey);
    const parsed: unknown = stored === null ? null : JSON.parse(stored);
    if (Array.isArray(parsed)) {
      return new Set(parsed.filter((id): id is string => typeof id === 'string' && reportIds.has(id)));
    }
  } catch {
    // The report list also works with browser storage disabled.
  }
  return new Set(initialDemoFavorites);
}

export function useDemoFavorites() {
  const [favorites, setFavorites] = useState(readFavorites);

  useEffect(() => {
    try {
      localStorage.setItem(storageKey, JSON.stringify(Array.from(favorites)));
    } catch {
      // Keep favorites in memory when the browser blocks storage.
    }
  }, [favorites]);

  function toggleFavorite(id: string) {
    setFavorites((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  return { favorites, toggleFavorite };
}
