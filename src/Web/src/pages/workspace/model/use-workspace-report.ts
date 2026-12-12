import { useCallback, useRef, useState } from 'react';
import { createReport, getReport, refreshReport, updateReport, type Report } from '@/entities/report';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import { isReportView, type ReportView } from '../lib/export-report';

type Options = {
  onLoaded?: (report: Report) => void;
  onReportIdChanged?: (reportId: string) => void;
  onNotice: (message: string) => void;
};

export function useWorkspaceReport({ onLoaded, onReportIdChanged, onNotice }: Options) {
  const { getAccessToken } = useAuth();
  const [report, setReport] = useState<Report | null>(null);
  const [titleOverride, setTitleOverride] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const loadedReportIdRef = useRef<string | null>(null);

  const loadReportById = useCallback(
    async (reportId: string, signal?: AbortSignal) => {
      const token = await getAccessToken();
      if (!token) return;
      const loaded = await getReport(reportId, token, signal);
      if (signal?.aborted) return;
      loadedReportIdRef.current = loaded.id;
      setReport(loaded);
      setTitleOverride(null);
      onLoaded?.(loaded);
    },
    [getAccessToken, onLoaded],
  );

  const clearReport = useCallback(() => {
    loadedReportIdRef.current = null;
    setReport(null);
    setTitleOverride(null);
  }, []);

  const saveReport = useCallback(
    async (newTitle: string, view: ReportView, lastResultId: string | null): Promise<boolean> => {
      const trimmedTitle = newTitle.trim();
      if (!trimmedTitle || isSaving) return false;
      setIsSaving(true);
      try {
        const token = await getAccessToken();
        if (!token) {
          onNotice('Сессия истекла. Выполните вход повторно.');
          return false;
        }

        const persistedViewMode = view === 'sql' ? 'text' : view;
        const updated = report?.id
          ? await updateReport(
              report.id,
              {
                title: trimmedTitle,
                viewMode: persistedViewMode,
                version: report.version,
              },
              token,
            )
          : await createReport(
              {
                title: trimmedTitle,
                resultId: lastResultId,
              },
              token,
            );

        loadedReportIdRef.current = updated.id;
        setReport(updated);
        setTitleOverride(updated.title);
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
    [getAccessToken, isSaving, onNotice, onReportIdChanged, report],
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
    titleOverride,
    isSaving,
    isRefreshing,
    loadedReportIdRef,
    loadReportById,
    clearReport,
    saveReport,
    refreshCurrentReport,
    resolveInitialView: (loaded: Report): ReportView | null =>
      isReportView(loaded.viewMode)
        ? loaded.viewMode
        : isReportView(loaded.defaultTab)
          ? loaded.defaultTab
          : null,
  };
}
