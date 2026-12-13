import { useCallback, useEffect, useRef, useState } from 'react';
import { saveDashboard, type DashboardDraft } from '@/entities/dashboard';
import {
  createReport,
  createReportShareLink,
  getReport,
  refreshReport,
  revokeReportShareLink,
  setReportFavorite,
  updateReport,
  type Report,
  type ReportShareLink,
  type ReportViewConfig,
} from '@/entities/report';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import type { ReportView } from '../lib/export-report';

type Options = {
  onLoaded?: (report: Report) => void;
  onReportIdChanged?: (reportId: string) => void;
  onNotice: (message: string) => void;
};

export type SaveReportPayload = {
  title: string;
  view: ReportView;
  viewConfig: ReportViewConfig;
  lastResultId: string | null;
  pendingResultId: string | null;
};

export function useWorkspaceReport({ onLoaded, onReportIdChanged, onNotice }: Options) {
  const { getAccessToken } = useAuth();
  const [report, setReport] = useState<Report | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [isUpdatingFavorite, setIsUpdatingFavorite] = useState(false);
  const pendingFavorites = useRef(new Set<string>());
  const loadedReportIdRef = useRef<string | null>(null);

  const session = useRef(new AbortController());

  useEffect(() => {
    if (session.current.signal.aborted) session.current = new AbortController();
    return () => session.current.abort();
  }, []);

  const selectReport = useCallback((next: Report | null) => {
    session.current.abort();
    session.current = new AbortController();
    setIsSaving(false);
    setIsRefreshing(false);
    loadedReportIdRef.current = next?.id ?? null;
    setReport(next);
    setIsUpdatingFavorite(next !== null && pendingFavorites.current.has(next.id));
  }, []);

  const clearReport = useCallback(() => selectReport(null), [selectReport]);

  const loadReportById = useCallback(
    async (reportId: string, signal?: AbortSignal, shareToken?: string | null): Promise<Report | null> => {
      if (loadedReportIdRef.current !== reportId) clearReport();
      const request = session.current.signal;
      const active = signal ? AbortSignal.any([signal, request]) : request;
      const token = await getAccessToken();
      if (!token || active.aborted) return null;
      const loaded = await getReport(reportId, token, active, shareToken);
      if (active.aborted) return null;
      selectReport(loaded);
      onLoaded?.(loaded);
      return loaded;
    },
    [clearReport, getAccessToken, onLoaded, selectReport],
  );

  const createShareLinkForReport = useCallback(async (reportId: string): Promise<ReportShareLink | null> => {
    const token = await getAccessToken();
    if (!token) {
      onNotice('Сессия истекла. Выполните вход повторно.');
      return null;
    }
    return createReportShareLink(reportId, token);
  }, [getAccessToken, onNotice]);

  const revokeShareLinkForReport = useCallback(async (reportId: string): Promise<boolean> => {
    const token = await getAccessToken();
    if (!token) {
      onNotice('Сессия истекла. Выполните вход повторно.');
      return false;
    }
    await revokeReportShareLink(reportId, token);
    return true;
  }, [getAccessToken, onNotice]);

  const fetchReportPreview = useCallback(
    async (reportId: string, signal?: AbortSignal): Promise<Report | null> => {
      const token = await getAccessToken();
      if (!token) return null;
      const preview = await getReport(reportId, token, signal);
      if (signal?.aborted) return null;
      return preview;
    },
    [getAccessToken],
  );

  const toggleFavorite = useCallback(async () => {
    if (report?.status !== 'saved' || isSaving || pendingFavorites.current.has(report.id)) return;
    const { id, isFavorite } = report;
    pendingFavorites.current.add(id);
    setIsUpdatingFavorite(true);
    onNotice('');
    try {
      const token = await getAccessToken();
      if (!token) {
        if (loadedReportIdRef.current === id) onNotice('Сессия истекла. Выполните вход повторно.');
        return;
      }
      await setReportFavorite(id, !isFavorite, token);
      setReport((current) => current?.id === id ? { ...current, isFavorite: !isFavorite } : current);
    } catch (err) {
      if (loadedReportIdRef.current === id) {
        onNotice(err instanceof ApiError ? err.message : 'Не удалось обновить избранное.');
      }
    } finally {
      pendingFavorites.current.delete(id);
      if (loadedReportIdRef.current === id) setIsUpdatingFavorite(false);
    }
  }, [getAccessToken, isSaving, onNotice, report]);

  const saveReport = useCallback(
    async ({ title, view, viewConfig, lastResultId, pendingResultId }: SaveReportPayload): Promise<boolean> => {
      const trimmedTitle = title.trim();
      if (!trimmedTitle || isSaving || isUpdatingFavorite) return false;
      const { signal } = session.current;
      setIsSaving(true);
      try {
        const token = await getAccessToken();
        if (signal.aborted) return false;
        if (!token) {
          onNotice('Сессия истекла. Выполните вход повторно.');
          return false;
        }

        const persistedViewMode = view === 'sql' ? 'text' : view;
        let updated: Report;
        if (report?.id) {
          updated = await updateReport(
            report.id,
            {
              title: trimmedTitle,
              viewMode: persistedViewMode,
              viewConfig,
              version: report.version,
              resultId: pendingResultId ?? undefined,
            },
            token,
            signal,
          );
        } else {
          const created = await createReport(
            {
              title: trimmedTitle,
              resultId: lastResultId,
            },
            token,
            signal,
          );
          if (signal.aborted) return false;
          updated = await updateReport(
            created.id,
            {
              viewMode: persistedViewMode,
              viewConfig,
              version: created.version,
            },
            token,
            signal,
          );
        }

        if (signal.aborted) return false;
        selectReport(updated);
        onReportIdChanged?.(updated.id);
        onNotice('Отчёт сохранён.');
        return true;
      } catch (err) {
        if (signal.aborted) return false;
        onNotice(err instanceof ApiError ? err.message : 'Не удалось сохранить отчёт.');
        return false;
      } finally {
        if (!signal.aborted) setIsSaving(false);
      }
    },
    [getAccessToken, isSaving, isUpdatingFavorite, onNotice, onReportIdChanged, report, selectReport],
  );

  async function saveDashboardWithReport(
    draft: DashboardDraft, token: string, id: string | undefined, version: number | undefined, viewConfig: ReportViewConfig,
  ) {
    const { signal } = session.current;
    const currentId = report?.id ?? null;
    const reportViewConfig = report?.status === 'draft' ? viewConfig : undefined;
    const request = { ...draft, reportId: report?.id, reportVersion: report?.version, reportViewConfig };
    const board = await saveDashboard(request, token, id, version);
    if (signal.aborted || loadedReportIdRef.current !== currentId) return board;

    if (report && reportViewConfig && board.reportId === report.id && board.reportVersion !== undefined) {
      selectReport({
        ...report, status: 'saved', version: board.reportVersion, viewConfig: reportViewConfig,
        defaultTab: reportViewConfig.defaultTab, viewMode: reportViewConfig.defaultTab,
      });
    }
    if (board.reportId) onReportIdChanged?.(board.reportId);
    onNotice(board.reportId && report?.status !== 'saved' ? 'Дашборд и отчёт сохранены.' : 'Дашборд сохранён.');
    return board;
  }

  const renameReport = useCallback(
    async (newTitle: string): Promise<boolean> => {
      const trimmedTitle = newTitle.trim();
      if (!report?.id || !trimmedTitle || isSaving || isUpdatingFavorite) return false;
      const { signal } = session.current;
      setIsSaving(true);
      try {
        const token = await getAccessToken();
        if (signal.aborted) return false;
        if (!token) {
          onNotice('Сессия истекла. Выполните вход повторно.');
          return false;
        }

        const updated = await updateReport(
          report.id,
          {
            title: trimmedTitle,
            version: report.version,
          },
          token,
          signal,
        );

        if (signal.aborted) return false;
        selectReport(updated);
        onNotice('Отчёт переименован.');
        return true;
      } catch (err) {
        if (signal.aborted) return false;
        onNotice(err instanceof ApiError ? err.message : 'Не удалось переименовать отчёт.');
        return false;
      } finally {
        if (!signal.aborted) setIsSaving(false);
      }
    },
    [getAccessToken, isSaving, isUpdatingFavorite, onNotice, report, selectReport],
  );

  const refreshCurrentReport = useCallback(async () => {
    if (!report?.id || isRefreshing) {
      onNotice('Нет сохранённого отчёта для обновления.');
      return;
    }
    const { signal } = session.current;
    setIsRefreshing(true);
    try {
      const token = await getAccessToken();
      if (signal.aborted) return;
      if (!token) {
        onNotice('Сессия истекла. Выполните вход повторно.');
        return;
      }
      const snapshot = await refreshReport(report.id, token, signal);
      if (signal.aborted) return;
      setReport((prev) => prev?.id === report.id ? { ...prev, currentSnapshot: snapshot } : prev);
      onNotice('Данные отчёта обновлены.');
    } catch (err) {
      if (!signal.aborted) onNotice(err instanceof ApiError ? err.message : 'Не удалось обновить данные отчёта.');
    } finally {
      if (!signal.aborted) setIsRefreshing(false);
    }
  }, [getAccessToken, isRefreshing, onNotice, report?.id]);

  return {
    report,
    isSaving,
    isRefreshing,
    isUpdatingFavorite,
    toggleFavorite,
    loadedReportIdRef,
    loadReportById,
    fetchReportPreview,
    clearReport,
    saveReport,
    saveDashboardWithReport,
    renameReport,
    refreshCurrentReport,
    createShareLink: () => (report?.id ? createShareLinkForReport(report.id) : Promise.resolve(null)),
    revokeShareLink: () => (report?.id ? revokeShareLinkForReport(report.id) : Promise.resolve(false)),
  };
}
