import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { listReports, setReportFavorite, type ListReportsParams, type ReportListResponse, type ReportSummary } from '@/entities/report';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import type { ReportFilters, ReportScope } from './report-history';

const SEARCH_DEBOUNCE_MS = 250;
const PAGE_SIZE = 100;

export function useReportsCatalog(
  scope: ReportScope,
  filters: ReportFilters,
  onNotice: (message: string) => void,
) {
  const { getAccessToken } = useAuth();
  const [query, setQuery] = useState(filters.query.trim());
  const { author, type, favorites, period, sort } = filters;
  const params = useMemo(() => ({
    scope, query, author, type, period, sort,
    favorites: scope === 'favorites' ? undefined : favorites,
  }), [scope, query, author, type, period, sort, favorites]);
  const [page, setPage] = useState({ params, offset: 0 });
  const offset = page.params === params ? page.offset : 0;
  const [catalog, setCatalog] = useState<{ params: ListReportsParams; data: ReportListResponse }>();
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [reloadTick, setReloadTick] = useState(0);
  const pending = useRef(new Set<string>());
  const [pendingIds, setPendingIds] = useState<ReadonlySet<string>>(new Set());

  useEffect(() => {
    const trimmed = filters.query.trim();
    if (!trimmed) {
      setQuery('');
      return;
    }
    const timer = window.setTimeout(() => setQuery(trimmed), SEARCH_DEBOUNCE_MS);
    return () => window.clearTimeout(timer);
  }, [filters.query]);

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    setIsLoading(true);
    setError(null);

    async function load() {
      try {
        const token = await getAccessToken();
        if (signal.aborted) return;
        if (!token) {
          setError('Сессия истекла. Выполните вход повторно.');
          return;
        }
        const data = await listReports({ ...params, offset, limit: PAGE_SIZE }, token, signal);
        if (signal.aborted) return;
        if (offset > 0 && offset >= data.total) {
          const lastPage = Math.max(0, Math.ceil(data.total / PAGE_SIZE) - 1);
          setPage({ params, offset: lastPage * PAGE_SIZE });
          return;
        }
        setCatalog({ params, data });
      } catch (err) {
        if (signal.aborted) return;
        setError(err instanceof ApiError ? err.message : 'Не удалось загрузить список отчётов.');
      } finally {
        if (!signal.aborted) setIsLoading(false);
      }
    }

    void load();
    return () => controller.abort();
  }, [params, offset, reloadTick, getAccessToken]);

  const reload = useCallback(() => {
    setIsLoading(true);
    setReloadTick((tick) => tick + 1);
  }, []);

  async function toggleFavorite(report: ReportSummary) {
    if (pending.current.has(report.id) || isLoading) return;
    pending.current.add(report.id);
    setPendingIds(new Set(pending.current));
    onNotice('');
    try {
      const token = await getAccessToken();
      if (!token) {
        onNotice('Сессия истекла. Выполните вход повторно.');
        return;
      }
      await setReportFavorite(report.id, !report.isFavorite, token);
      // Состав и порядок текущей страницы могли измениться, в том числе при смене вкладки.
      reload();
    } catch (err) {
      onNotice(err instanceof ApiError ? err.message : 'Не удалось обновить избранное.');
      if (err instanceof ApiError && (err.status === 403 || err.status === 404)) reload();
    } finally {
      pending.current.delete(report.id);
      setPendingIds(new Set(pending.current));
    }
  }

  const current = catalog?.params === params && catalog.data.offset === offset ? catalog.data : undefined;
  return {
    items: current?.items ?? [],
    total: current?.total ?? 0,
    authors: catalog?.params.scope === scope ? catalog.data.authors : [],
    offset,
    previousPage: () => setPage({ params, offset: Math.max(0, offset - PAGE_SIZE) }),
    nextPage: () => setPage({ params, offset: offset + PAGE_SIZE }),
    isLoading: isLoading || (!current && !error),
    error,
    reload,
    pendingIds,
    toggleFavorite,
  };
}
