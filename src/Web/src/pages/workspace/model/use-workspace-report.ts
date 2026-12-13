import { useCallback, useRef, useState } from 'react';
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

  const selectReport = useCallback((next: Report | null) => {
    loadedReportIdRef.current = next?.id ?? null;
    setReport(next);
    setIsUpdatingFavorite(next !== null && pendingFavorites.current.has(next.id));
  }, []);

  const clearReport = useCallback(() => selectReport(null), [selectReport]);

  const loadReportById = useCallback(
    async (reportId: string, signal?: AbortSignal, shareToken?: string | null): Promise<boolean> => {
      if (loadedReportIdRef.current !== reportId) clearReport();
      const token = await getAccessToken();
      if (!token || signal?.aborted) return false;
      const loaded = await getReport(reportId, token, signal, shareToken);
      if (signal?.aborted) return false;
      selectReport(loaded);
      onLoaded?.(loaded);
      return true;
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
      setIsSaving(true);
      try {
        const token = await getAccessToken();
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
          );
        } else {
          const created = await createReport(
            {
              title: trimmedTitle,
              resultId: lastResultId,
            },
            token,
          );
          updated = await updateReport(
            created.id,
            {
              viewMode: persistedViewMode,
              viewConfig,
              version: created.version,
            },
            token,
          );
        }

        selectReport(updated);
        onReportIdChanged?.(updated.id);
        onNotice('Отчёт сохранён.');
        return true;
      } catch (err) {
        onNotice(err instanceof ApiError ? err.message : 'Не удалось сохранить отчёт.');
        return false;
      } finally {
        setIsSaving(false);
      }
    },
    [getAccessToken, isSaving, isUpdatingFavorite, onNotice, onReportIdChanged, report, selectReport],
  );

  const renameReport = useCallback(
    async (newTitle: string): Promise<boolean> => {
      const trimmedTitle = newTitle.trim();
      if (!report?.id || !trimmedTitle || isSaving || isUpdatingFavorite) return false;
      setIsSaving(true);
      try {
        const token = await getAccessToken();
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
        );

        selectReport(updated);
        onNotice('Отчёт переименован.');
        return true;
      } catch (err) {
        onNotice(err instanceof ApiError ? err.message : 'Не удалось переименовать отчёт.');
        return false;
      } finally {
        setIsSaving(false);
      }
    },
    [getAccessToken, isSaving, isUpdatingFavorite, onNotice, report, selectReport],
  );

  const refreshCurrentReport = useCallback(async () => {
    if (!report?.id || isRefreshing) {
      onNotice('Нет сохранённого отчёта для обновления.');
      return;
    }
    setIsRefreshing(true);
    try {
      const token = await getAccessToken();
      if (!token) {
        onNotice('Сессия истекла. Выполните вход повторно.');
        return;
      }
      const snapshot = await refreshReport(report.id, token);
      setReport((prev) => (prev ? { ...prev, currentSnapshot: snapshot } : prev));
      onNotice('Данные отчёта обновлены.');
    } catch (err) {
      onNotice(err instanceof ApiError ? err.message : 'Не удалось обновить данные отчёта.');
    } finally {
      setIsRefreshing(false);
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
    renameReport,
    refreshCurrentReport,
    createShareLink: () => (report?.id ? createShareLinkForReport(report.id) : Promise.resolve(null)),
    revokeShareLink: () => (report?.id ? revokeShareLinkForReport(report.id) : Promise.resolve(false)),
  };
}
