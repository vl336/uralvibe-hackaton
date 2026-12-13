import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router';
import type { AnalyticsChart, CompletedAnalyticsResult, ConversationHistory } from '@/entities/analytics';
import type { Report } from '@/entities/report';
import type { ExportFormat } from '@/features/export-result';
import { ApiError } from '@/shared/api';
import type { ChartRow, ChartSpec } from '@/shared/ui/charts';
import {
  exportReportFile,
  inferColumns,
  isReportView,
  stripRechartsBlocks,
  type ReportView,
} from '../lib/export-report';
import { useWorkspaceChat } from './use-workspace-chat';
import { useWorkspaceReport } from './use-workspace-report';

export type { ReportView } from '../lib/export-report';

type WorkspaceLocationState = { initialQuestion?: string } | null;

export function useWorkspace() {
  const [params, setParams] = useSearchParams();
  const location = useLocation();
  const navigate = useNavigate();
  const latestLocation = useRef(location);

  useLayoutEffect(() => {
    latestLocation.current = location;
  }, [location]);

  const white = params.get('theme') === 'white';
  const urlConversationId = params.get('conversationId');
  const urlReportId = params.get('reportId');
  const urlShareToken = params.get('share');

  const [conversationId, setConversationId] = useState<string>(
    () => urlConversationId || crypto.randomUUID(),
  );

  const [conversationTitle, setConversationTitle] = useState<string | null>(null);
  const [lastResultId, setLastResultId] = useState<string | null>(null);
  const [lastCompletedCharts, setLastCompletedCharts] = useState<AnalyticsChart[]>([]);
  const [lastExecutedSql, setLastExecutedSql] = useState('');
  const [lastAnswerText, setLastAnswerText] = useState('');
  const [suggestedTitle, setSuggestedTitle] = useState<string | null>(null);

  const [view, setView] = useState<ReportView>('table');
  const [filterColumn, setFilterColumn] = useState('');
  const [filterValue, setFilterValue] = useState('');
  const [visibleColumnsOverride, setVisibleColumnsOverride] = useState<string[] | null>(null);
  const [notice, setNotice] = useState('');

  const loadedConversationIdRef = useRef<string | null>(null);

  const handleReportLoaded = useCallback((loaded: Report) => {
    setVisibleColumnsOverride(loaded.viewConfig?.visibleColumns ?? null);
    setFilterColumn('');
    setFilterValue('');
    if (loaded.executedSql) {
      setLastExecutedSql(loaded.executedSql);
    }
    if (loaded.sourceText) {
      setLastAnswerText(loaded.sourceText);
    }
    const nextView = isReportView(loaded.viewMode)
      ? loaded.viewMode
      : isReportView(loaded.defaultTab)
        ? loaded.defaultTab
        : null;
    if (nextView && loaded.currentSnapshot) {
      setView(nextView === 'text' ? 'table' : nextView);
    }
  }, []);

  const handleReportIdChanged = useCallback(
    (reportId: string) => {
      setParams(
        (current) => {
          const next = new URLSearchParams(current);
          next.set('reportId', reportId);
          return next;
        },
        { replace: true },
      );
    },
    [setParams],
  );

  const reportState = useWorkspaceReport({
    onLoaded: handleReportLoaded,
    onReportIdChanged: handleReportIdChanged,
    onNotice: setNotice,
  });

  const { loadReportById, clearReport, loadedReportIdRef } = reportState;

  const handleHistory = useCallback(async (history: ConversationHistory, signal: AbortSignal) => {
    loadedConversationIdRef.current = history.conversationId;
    setConversationTitle(history.title ?? null);
    const lastItem = history.items.at(-1);
    if (!lastItem) return;
    setLastResultId(lastItem.resultId);
    setLastExecutedSql(lastItem.executedSql.join('\n\n'));
    setLastAnswerText(lastItem.answer);
    setSuggestedTitle(lastItem.suggestedReportTitle ?? null);
    setLastCompletedCharts([]);
    if (!urlReportId) {
      clearReport();
      setView('text');
    }
    const latestReportId = [...history.items].reverse().find((item) => item.reportId)?.reportId;
    if (latestReportId && !urlReportId && !lastItem.needsClarification) {
      await loadReportById(latestReportId, signal);
    }
  }, [clearReport, loadReportById, urlReportId]);

  const handleCompleted = useCallback(async (result: CompletedAnalyticsResult, signal: AbortSignal) => {
    loadedConversationIdRef.current = result.conversationId;
    setConversationId(result.conversationId);
    setLastResultId(result.resultId);
    setLastCompletedCharts(result.charts);
    setLastExecutedSql(result.executedSql.join('\n\n'));
    setLastAnswerText(result.answer);
    if (result.suggestedReportTitle) setSuggestedTitle(result.suggestedReportTitle);
    if (!result.needsClarification) {
      if (result.charts.length > 0) setView('chart');
      else if (result.reportId) setView('table');
      else if (result.executedSql.length > 0) setView('text');
    }
    if (result.reportId) {
      try {
        await loadReportById(result.reportId, signal);
      } catch (err) {
        if (!signal.aborted) {
          setNotice(err instanceof ApiError ? err.message : 'Не удалось загрузить отчёт.');
        }
      }
    } else {
      clearReport();
      setVisibleColumnsOverride(null);
      setFilterColumn('');
      setFilterValue('');
    }
    if (signal.aborted) return;
    const { pathname, search, hash } = latestLocation.current;
    const next = new URLSearchParams(search);
    next.set('conversationId', result.conversationId);
    if (result.reportId) next.set('reportId', result.reportId);
    else next.delete('reportId');
    void navigate({ pathname, search: next.toString(), hash }, { replace: true });
  }, [clearReport, loadReportById, navigate]);

  const { loadHistory, resetChat, ...chat } = useWorkspaceChat({
    conversationId,
    onHistory: handleHistory,
    onCompleted: handleCompleted,
    onNotice: setNotice,
  });

  const resetConversation = useCallback((nextId: string) => {
    resetChat();
    loadedConversationIdRef.current = null;
    setConversationId(nextId);
    setConversationTitle(null);
    clearReport();
    setLastResultId(null);
    setLastCompletedCharts([]);
    setLastExecutedSql('');
    setLastAnswerText('');
    setSuggestedTitle(null);
    setVisibleColumnsOverride(null);
    setFilterColumn('');
    setFilterValue('');
    setView('table');
    setNotice('');
  }, [clearReport, resetChat]);

  useEffect(() => {
    const controller = new AbortController();
    const state = location.state as WorkspaceLocationState;
    const initialQuestion = state?.initialQuestion?.trim();

    if (initialQuestion) {
      void navigate(`${location.pathname}${location.search}`, { replace: true, state: null });
      void chat.sendMessage(initialQuestion, urlConversationId || conversationId);
      return chat.cancelStream;
    }

    if (urlConversationId && loadedConversationIdRef.current !== urlConversationId) {
      resetConversation(urlConversationId);
      void loadHistory(urlConversationId, controller.signal);
    }

    if (urlReportId && loadedReportIdRef.current !== urlReportId) {
      void loadReportById(urlReportId, controller.signal, urlShareToken)
        .then((loaded) => {
          if (loaded && !controller.signal.aborted && urlShareToken) {
            setParams(
              (current) => {
                const next = new URLSearchParams(current);
                next.delete('share');
                return next;
              },
              { replace: true },
            );
          }
        })
        .catch((err) => {
          if (!controller.signal.aborted && err instanceof ApiError) setNotice(err.message);
        });
    }

    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [urlConversationId, urlReportId]);

  const startNewChat = useCallback(() => {
    const nextId = crypto.randomUUID();
    resetConversation(nextId);
    loadedConversationIdRef.current = nextId;
    setParams(
      (current) => {
        const next = new URLSearchParams();
        if (current.get('theme') === 'white') next.set('theme', 'white');
        next.set('conversationId', nextId);
        return next;
      },
      { replace: true },
    );
  }, [resetConversation, setParams]);

  const rawRows: readonly ChartRow[] = useMemo(() => {
    if (reportState.report?.currentSnapshot?.rows) return reportState.report.currentSnapshot.rows;
    if (lastCompletedCharts[0]?.data.rows) return lastCompletedCharts[0].data.rows;
    return [];
  }, [lastCompletedCharts, reportState.report]);

  const allColumns: string[] = useMemo(() => {
    if (reportState.report?.currentSnapshot?.columns.length) {
      return reportState.report.currentSnapshot.columns;
    }
    return inferColumns(rawRows);
  }, [rawRows, reportState.report]);

  const visibleColumns: string[] = useMemo(() => {
    if (visibleColumnsOverride) {
      const valid = visibleColumnsOverride.filter((c) => allColumns.includes(c));
      if (valid.length > 0 || allColumns.length === 0) return valid;
    }
    return allColumns;
  }, [allColumns, visibleColumnsOverride]);

  const filteredRows: readonly ChartRow[] = useMemo(() => {
    if (!filterColumn || !filterValue.trim()) return rawRows;
    const needle = filterValue.trim().toLowerCase();
    return rawRows.filter((row) => {
      const cell = row[filterColumn];
      return cell != null && String(cell).toLowerCase().includes(needle);
    });
  }, [filterColumn, filterValue, rawRows]);

  const activeChartSpec: ChartSpec | null = useMemo(() => {
    if (reportState.report?.chartSpec) return reportState.report.chartSpec;
    if (reportState.report?.panels[0]?.chartSpec) return reportState.report.panels[0].chartSpec;
    if (!reportState.report && lastCompletedCharts[0]?.chartSpec) return lastCompletedCharts[0].chartSpec;
    return null;
  }, [lastCompletedCharts, reportState.report]);

  const executedSql = lastExecutedSql || reportState.report?.currentSnapshot?.executedSql || reportState.report?.executedSql || '';
  const answerText = stripRechartsBlocks(reportState.report?.sourceText || lastAnswerText);
  const title =
    reportState.report?.title ??
    reportState.report?.suggestedTitle ??
    suggestedTitle ??
    'Новый отчёт';

  return {
    white,
    conversationId,
    conversationTitle,
    ...chat,
    report: reportState.report,
    title,
    saved: reportState.report?.status === 'saved',
    view,
    setView,
    allColumns,
    visibleColumns,
    setVisibleColumns: setVisibleColumnsOverride,
    rawRows,
    filteredRows,
    filterColumn,
    filterValue,
    setFilter: (column: string, value: string) => {
      setFilterColumn(column);
      setFilterValue(value);
    },
    activeChartSpec,
    executedSql,
    answerText,
    truncated:
      reportState.report?.currentSnapshot?.truncated ?? lastCompletedCharts[0]?.data.truncated ?? false,
    notice,
    setNotice,
    isSaving: reportState.isSaving,
    isRefreshing: reportState.isRefreshing,
    isUpdatingFavorite: reportState.isUpdatingFavorite,
    toggleFavorite: reportState.toggleFavorite,
    startNewChat,
    saveReport: (newTitle: string) => reportState.saveReport(newTitle, view, lastResultId),
    refreshCurrentReport: reportState.refreshCurrentReport,
    createShareLink: reportState.createShareLink,
    revokeShareLink: reportState.revokeShareLink,
    exportFile: (format: ExportFormat) =>
      exportReportFile({
        format,
        executedSql,
        answerText,
        allColumns,
        visibleColumns,
        rows: filteredRows,
        onNotice: setNotice,
      }),
  };
}
