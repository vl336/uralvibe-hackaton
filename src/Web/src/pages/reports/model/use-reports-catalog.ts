import { useCallback, useEffect, useRef, useState } from 'react';
import {
  addReportFavorite,
  listReports,
  removeReportFavorite,
  type ReportSummary,
} from '@/entities/report';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import type { ReportFilters, ReportScope } from './report-history';

const SEARCH_DEBOUNCE_MS = 250;

export function useReportsCatalog(
  scope: ReportScope,
  filters: ReportFilters,
  onNotice: (message: string) => void,
) {
  const { getAccessToken } = useAuth();
  const [items, setItems] = useState<ReportSummary[]>([]);
  const [total, setTotal] = useState(0);
  const [authors, setAuthors] = useState<string[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [reloadTick, setReloadTick] = useState(0);
  const [debouncedQuery, setDebouncedQuery] = useState(filters.query);
  const pendingFavoriteIds = useRef(new Set<string>());

  useEffect(() => {
    const trimmed = filters.query.trim();
    if (!trimmed) {
      setDebouncedQuery('');
      return;
    }
    const timer = window.setTimeout(() => {
      setDebouncedQuery(trimmed);
    }, SEARCH_DEBOUNCE_MS);
    return () => window.clearTimeout(timer);
  }, [filters.query]);

  useEffect(() => {
    const controller = new AbortController();
    setIsLoading(true);
    setError(null);

    void (async () => {
      try {
        const token = await getAccessToken();
        if (controller.signal.aborted) return;
        if (!token) {
          setError('Сессия истекла. Выполните вход повторно.');
          setIsLoading(false);
          return;
        }

        const response = await listReports(
          {
            scope,
            query: debouncedQuery || undefined,
            author: scope === 'shared' && filters.author ? filters.author : undefined,
            type: filters.type,
            favorites: filters.favorites,
            period: filters.period,
            sort: filters.sort,
            offset: 0,
            limit: 100,
          },
          token,
          controller.signal,
        );

        if (controller.signal.aborted) return;
        setItems(response.items);
        setTotal(response.total);
        setAuthors(response.authors);
      } catch (err) {
        if (controller.signal.aborted) return;
        setError(err instanceof ApiError ? err.message : 'Не удалось загрузить список отчётов.');
      } finally {
        if (!controller.signal.aborted) {
          setIsLoading(false);
        }
      }
    })();

    return () => controller.abort();
  }, [
    scope,
    debouncedQuery,
    filters.author,
    filters.type,
    filters.favorites,
    filters.period,
    filters.sort,
    reloadTick,
    getAccessToken,
  ]);

  const reload = useCallback(() => {
    setReloadTick((tick) => tick + 1);
  }, []);

  const toggleFavorite = useCallback(
    async (reportId: string) => {
      if (pendingFavoriteIds.current.has(reportId)) return;
      const target = items.find((item) => item.id === reportId);
      if (!target) return;

      const nextFavorite = !target.isFavorite;
      pendingFavoriteIds.current.add(reportId);

      const previousItems = items;
      const previousTotal = total;

      if (filters.favorites === 'only' && !nextFavorite) {
        setItems((current) => current.filter((item) => item.id !== reportId));
        setTotal((current) => Math.max(0, current - 1));
      } else {
        setItems((current) =>
          current.map((item) => (item.id === reportId ? { ...item, isFavorite: nextFavorite } : item)),
        );
      }

      try {
        const token = await getAccessToken();
        if (!token) {
          throw new Error('Сессия истекла. Выполните вход повторно.');
        }

        if (nextFavorite) {
          await addReportFavorite(reportId, token);
        } else {
          await removeReportFavorite(reportId, token);
        }
      } catch (err) {
        setItems(previousItems);
        setTotal(previousTotal);
        onNotice(
          err instanceof ApiError || err instanceof Error
            ? err.message
            : 'Не удалось обновить избранное.',
        );
      } finally {
        pendingFavoriteIds.current.delete(reportId);
      }
    },
    [filters.favorites, getAccessToken, items, onNotice, total],
  );

  return {
    items,
    total,
    authors,
    isLoading,
    error,
    reload,
    toggleFavorite,
  };
}
