import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router';
import {
  getConversation,
  streamAnalyticsChat,
  type AnalyticsChart,
  type ChatMessage,
  type CompletedAnalyticsResult,
} from '@/entities/analytics';
import type { Report } from '@/entities/report';
import { useAuth } from '@/features/auth';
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
import { useWorkspaceReport } from './use-workspace-report';

export type { ReportView } from '../lib/export-report';

type WorkspaceLocationState = { initialQuestion?: string } | null;

export function useWorkspace() {
  const { getAccessToken } = useAuth();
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

  const [conversationId, setConversationId] = useState<string>(
    () => urlConversationId || crypto.randomUUID(),
  );
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [conversationTitle, setConversationTitle] = useState<string | null>(null);
  const [isStreaming, setIsStreaming] = useState(false);
  const [streamingAnswer, setStreamingAnswer] = useState('');
  const [activeTool, setActiveTool] = useState<string | null>(null);
  const [loadingHistory, setLoadingHistory] = useState(false);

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

  const streamAbortRef = useRef<AbortController | null>(null);
  const historyAbortRef = useRef<AbortController | null>(null);
  const consumedInitialKeyRef = useRef<string | null>(null);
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

  const clearResult = useCallback(() => {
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
  }, [clearReport]);

  const loadConversationHistory = useCallback(
    async (targetId: string, routeSignal?: AbortSignal) => {
      historyAbortRef.current?.abort();
      const controller = new AbortController();
      historyAbortRef.current = controller;
      const signal = routeSignal ? AbortSignal.any([controller.signal, routeSignal]) : controller.signal;
      setLoadingHistory(true);
      try {
        const token = await getAccessToken();
        if (!token) return;
        const history = await getConversation(targetId, token, { limit: 50, signal });
        if (signal.aborted) return;
        loadedConversationIdRef.current = targetId;
        setConversationTitle(history.title ?? null);

        const restored: ChatMessage[] = [];
        for (const item of history.items) {
          restored.push({
            id: `${item.position}-q`,
            role: 'user',
            text: item.question,
            createdAt: item.createdAt,
          });
          restored.push({
            id: `${item.position}-a`,
            role: 'assistant',
            text: stripRechartsBlocks(item.answer),
            needsClarification: item.needsClarification,
            resultId: item.resultId,
            executedSql: item.executedSql,
            charts: item.charts,
            suggestedReportTitle: item.suggestedReportTitle,
            reportId: item.reportId,
            createdAt: item.createdAt,
          });
        }
        setMessages(restored);

        const lastItem = history.items[history.items.length - 1];
        if (lastItem) {
          setLastResultId(lastItem.resultId);
          setLastExecutedSql(lastItem.executedSql.join('\n\n'));
          setLastAnswerText(lastItem.answer);
          setSuggestedTitle(lastItem.suggestedReportTitle ?? null);
          setLastCompletedCharts([]);
          if (!urlReportId) {
            clearReport();
            setView('text');
            if (lastItem.reportId) await loadReportById(lastItem.reportId, signal);
          }
        }
      } catch (err) {
        if (signal.aborted) return;
        if (err instanceof ApiError && err.status === 404) {
          setMessages([]);
          setConversationTitle(null);
        } else {
          setNotice(err instanceof ApiError ? err.message : 'Не удалось загрузить историю диалога.');
        }
      } finally {
        if (historyAbortRef.current === controller) {
          historyAbortRef.current = null;
          if (!signal.aborted) setLoadingHistory(false);
        }
      }
    },
    [clearReport, getAccessToken, loadReportById, urlReportId],
  );

  const cancelStream = useCallback(() => {
    streamAbortRef.current?.abort();
    streamAbortRef.current = null;
    setIsStreaming(false);
    setStreamingAnswer('');
    setActiveTool(null);
  }, []);

  const sendMessage = useCallback(
    async (question: string, targetConversationId?: string) => {
      const trimmed = question.trim();
      if (!trimmed) return;

      const activeConvId = targetConversationId ?? conversationId;
      streamAbortRef.current?.abort();
      const controller = new AbortController();
      streamAbortRef.current = controller;

      const userMessageId = crypto.randomUUID();
      setMessages((prev) => [...prev, { id: userMessageId, role: 'user', text: trimmed }]);
      setIsStreaming(true);
      setStreamingAnswer('');
      setActiveTool(null);

      let completedResult: CompletedAnalyticsResult | null = null;
      try {
        const token = await getAccessToken();
        if (!token) {
          setNotice('Сессия истекла. Выполните вход повторно.');
          return;
        }
        await streamAnalyticsChat(
          { question: trimmed, conversationId: activeConvId },
          {
            accessToken: token,
            signal: controller.signal,
            callbacks: {
              onTextDelta: (text) => setStreamingAnswer((prev) => prev + text),
              onToolStarted: ({ name }) => setActiveTool(name),
              onToolCompleted: () => setActiveTool(null),
              onCompleted: (result) => {
                completedResult = result;
                loadedConversationIdRef.current = result.conversationId;
                setConversationId(result.conversationId);
                setLastResultId(result.resultId);
                setLastCompletedCharts(result.charts);
                setLastExecutedSql(result.executedSql.join('\n\n'));
                setLastAnswerText(result.answer);
                if (result.suggestedReportTitle) {
                  setSuggestedTitle(result.suggestedReportTitle);
                }
                if (!result.reportId) {
                  clearReport();
                  setVisibleColumnsOverride(null);
                  setFilterColumn('');
                  setFilterValue('');
                }
                setMessages((prev) => [
                  ...prev,
                  {
                    id: result.resultId,
                    role: 'assistant',
                    text: stripRechartsBlocks(result.answer),
                    needsClarification: result.needsClarification,
                    resultId: result.resultId,
                    executedSql: result.executedSql,
                    charts: result.charts,
                    suggestedReportTitle: result.suggestedReportTitle,
                    reportId: result.reportId,
                  },
                ]);
                if (!result.needsClarification) {
                  if (result.charts.length > 0) setView('chart');
                  else if (result.reportId) setView('table');
                  else if (result.executedSql.length > 0) setView('text');
                }
              },
              onError: (err) => {
                if (err.statusCode === 409) {
                  setNotice('Диалог был обновлён. История перезагружена.');
                  void loadConversationHistory(activeConvId, controller.signal);
                } else {
                  setNotice(err.message);
                }
              },
            },
          },
        );

        const completed = completedResult as CompletedAnalyticsResult | null;
        if (completed && !controller.signal.aborted) {
          if (completed.reportId) {
            try {
              await loadReportById(completed.reportId, controller.signal);
            } catch (err) {
              if (err instanceof ApiError && !controller.signal.aborted) {
                setNotice(err.message);
              }
            }
          }
          if (controller.signal.aborted) return;
          const { pathname, search, hash } = latestLocation.current;
          const next = new URLSearchParams(search);
          next.set('conversationId', completed.conversationId);
          if (completed.reportId) next.set('reportId', completed.reportId);
          else next.delete('reportId');
          void navigate({ pathname, search: next.toString(), hash }, { replace: true });
        }
      } catch (err) {
        if (controller.signal.aborted && !completedResult) {
          setMessages((prev) => prev.filter((m) => m.id !== userMessageId));
        } else if (!controller.signal.aborted) {
          setNotice(
            err instanceof ApiError ? err.message : 'Не удалось получить ответ от аналитического агента.',
          );
        }
      } finally {
        if (streamAbortRef.current === controller) {
          streamAbortRef.current = null;
          setIsStreaming(false);
          setStreamingAnswer('');
          setActiveTool(null);
        }
      }
    },
    [clearReport, conversationId, getAccessToken, loadConversationHistory, loadReportById, navigate],
  );

  useEffect(() => {
    const controller = new AbortController();
    const state = location.state as WorkspaceLocationState;
    const initialQuestion = state?.initialQuestion?.trim();

    if (initialQuestion && consumedInitialKeyRef.current !== location.key) {
      consumedInitialKeyRef.current = location.key;
      const targetId = urlConversationId || conversationId;
      void navigate({ pathname: location.pathname, search: location.search, hash: location.hash }, { replace: true });
      void sendMessage(initialQuestion, targetId);
      return () => {
        controller.abort();
        streamAbortRef.current?.abort();
        streamAbortRef.current = null;
        consumedInitialKeyRef.current = null;
      };
    }

    if (urlConversationId && loadedConversationIdRef.current !== urlConversationId) {
      cancelStream();
      loadedConversationIdRef.current = null;
      setConversationId(urlConversationId);
      setMessages([]);
      setConversationTitle(null);
      clearResult();
      void loadConversationHistory(urlConversationId, controller.signal);
    }

    if (urlReportId && loadedReportIdRef.current !== urlReportId) {
      void loadReportById(urlReportId, controller.signal)
        .then(() => {
          // View synchronization happens via loaded report state if needed
        })
        .catch((err) => {
          if (!controller.signal.aborted && err instanceof ApiError) {
            setNotice(err.message);
          }
        });
    }

    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [urlConversationId, urlReportId]);

  useEffect(() => () => {
    streamAbortRef.current?.abort();
    streamAbortRef.current = null;
    historyAbortRef.current?.abort();
    historyAbortRef.current = null;
  }, []);

  const startNewChat = useCallback(() => {
    cancelStream();
    historyAbortRef.current?.abort();
    setLoadingHistory(false);
    const nextId = crypto.randomUUID();
    loadedConversationIdRef.current = nextId;
    setConversationId(nextId);
    setMessages([]);
    setConversationTitle(null);
    clearResult();
    const { pathname, search } = latestLocation.current;
    const next = new URLSearchParams({ conversationId: nextId });
    if (new URLSearchParams(search).get('theme') === 'white') next.set('theme', 'white');
    void navigate({ pathname, search: next.toString() }, { replace: true });
  }, [cancelStream, clearResult, navigate]);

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
    reportState.titleOverride ??
    reportState.report?.title ??
    reportState.report?.suggestedTitle ??
    suggestedTitle ??
    'Новый отчёт';

  return {
    white,
    conversationId,
    conversationTitle,
    messages,
    isStreaming,
    streamingAnswer,
    activeTool,
    loadingHistory,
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
    sendMessage,
    cancelStream,
    startNewChat,
    saveReport: (newTitle: string) => reportState.saveReport(newTitle, view, lastResultId),
    refreshCurrentReport: reportState.refreshCurrentReport,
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
