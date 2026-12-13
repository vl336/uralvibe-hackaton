import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router';
import { visibleAnswer, type AnalyticsChart, type CompletedAnalyticsResult, type ConversationHistory } from '@/entities/analytics';
import type { saveDashboard } from '@/entities/dashboard';
import type { Report, ReportFilterRule, ReportViewConfig } from '@/entities/report';
import type { ExportFormat } from '@/features/export-result';
import { ApiError } from '@/shared/api';
import type { ChartView } from '@/shared/ui/charts';
import { useWorkspaceChat } from '@/widgets/analytics-chat';
import {
  exportReportFile,
  isReportView,
  type ReportView,
} from '../lib/export-report';
import { reportTable, savedColumns } from './report-table';
import { hasLayoutChanged, type ChartLayout } from './chart-layout';
import { filterChart, filterRows, orderCharts, reportCharts } from './report-charts';
import { useWorkspaceReport } from './use-workspace-report';

export type { ReportView } from '../lib/export-report';

type WorkspaceLocationState = { initialQuestion?: string } | null;

type PendingPreview = {
  report: Report;
  resultId: string;
};

function extractFilter(report: Report | null): { column: string; value: string } {
  const first = report?.viewConfig?.filters?.[0];
  if (!first?.column) return { column: '', value: '' };
  return { column: first.column, value: first.value == null ? '' : String(first.value) };
}

function toPersistedViewMode(view: ReportView): 'table' | 'chart' | 'text' {
  return view === 'sql' ? 'text' : view;
}

function resolveReportView(report: Report | null): ReportView {
  if (!report) return 'table';
  const raw = isReportView(report.viewMode)
    ? report.viewMode
    : isReportView(report.defaultTab)
      ? report.defaultTab
      : null;
  if (!raw) return 'table';
  return raw === 'sql' ? 'text' : raw;
}

function buildUpdatedFilters(
  baseFilters: readonly ReportFilterRule[],
  filterColumn: string,
  filterValue: string,
  filterChanged: boolean,
): ReportFilterRule[] {
  if (!filterChanged) return [...baseFilters];
  const rest = baseFilters.slice(1);
  if (!filterColumn) return rest;
  const first: ReportFilterRule = {
    column: filterColumn,
    operator: baseFilters[0]?.operator ?? 'contains',
    value: filterValue,
  };
  return [first, ...rest];
}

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
  const [chartLayout, setChartLayout] = useState<ChartLayout | null>(null);
  const [chartViewChanges, setChartViewChanges] = useState<Record<string, ChartView>>({});
  const [pendingPreview, setPendingPreview] = useState<PendingPreview | null>(null);
  const [parametersResetKey, setParametersResetKey] = useState(0);
  const [loadError, setLoadError] = useState('');
  const [notice, setNotice] = useState('');

  const loadedConversationIdRef = useRef<string | null>(null);

  const handleReportLoaded = useCallback((loaded: Report) => {
    const initialFilter = extractFilter(loaded);
    setChartLayout(null);
    setChartViewChanges({});
    setPendingPreview(null);
    setVisibleColumnsOverride(savedColumns(loaded));
    setFilterColumn(initialFilter.column);
    setFilterValue(initialFilter.value);
    setParametersResetKey((key) => key + 1);
    if (loaded.executedSql) {
      setLastExecutedSql(loaded.executedSql);
    }
    if (loaded.sourceText) {
      setLastAnswerText(loaded.sourceText);
    }
    if (loaded.currentSnapshot || loaded.sourceText) {
      setView(resolveReportView(loaded));
    }
  }, []);

  const handleReportIdChanged = useCallback(
    (reportId: string) => {
      setParams(
        (current) => {
          const next = new URLSearchParams(current);
          next.delete('dashboardId');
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

  const { loadReportById, fetchReportPreview, clearReport, loadedReportIdRef } = reportState;

  const handleHistory = useCallback(async (history: ConversationHistory, signal: AbortSignal) => {
    loadedConversationIdRef.current = history.conversationId;
    setConversationTitle(history.title ?? null);
    const lastItem = history.items.at(-1);
    if (!lastItem) return;
    if (!urlReportId) {
      setLastResultId(lastItem.resultId);
      setLastExecutedSql(lastItem.executedSql.join('\n\n'));
      setLastAnswerText(lastItem.answer);
      setSuggestedTitle(lastItem.suggestedReportTitle ?? null);
      setLastCompletedCharts([]);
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

    if (result.needsClarification && reportState.report) return;
    const isSavedReportOpen = reportState.report?.status === 'saved';
    const canEditReport = reportState.report?.capabilities?.canEdit ?? true;
    if (isSavedReportOpen && reportState.report) {
      if (canEditReport && !result.needsClarification && result.reportId) {
        try {
          const previewReport = await fetchReportPreview(result.reportId, signal);
          if (signal.aborted) return;
          if (previewReport) {
            setPendingPreview({ report: previewReport, resultId: result.resultId });
            setChartLayout(null);
            setChartViewChanges({});
            setLastResultId(result.resultId);
            setLastCompletedCharts(result.charts);
            setLastExecutedSql(result.executedSql.join('\n\n'));
            setLastAnswerText(result.answer);
            setVisibleColumnsOverride(null);
            setFilterColumn('');
            setFilterValue('');
            setParametersResetKey((key) => key + 1);
            if (result.charts.length > 0) setView('chart');
            else setView('table');
            setNotice('В чате получен новый результат. Нажмите «Сохранить изменения», чтобы применить его к отчёту.');
          }
        } catch (err) {
          if (!signal.aborted) {
            setNotice(err instanceof ApiError ? err.message : 'Не удалось загрузить предпросмотр результата.');
          }
        }
      }
      if (signal.aborted) return;
      const { pathname, search, hash } = latestLocation.current;
      const next = new URLSearchParams(search);
      next.set('conversationId', result.conversationId);
      next.delete('dashboardId');
      next.delete('shareToken');
      next.set('reportId', reportState.report.id);
      void navigate({ pathname, search: next.toString(), hash }, { replace: true });
      return;
    }

    setLastResultId(result.resultId);
    setLastCompletedCharts(result.charts);
    setChartLayout(null);
    setChartViewChanges({});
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
      setParametersResetKey((key) => key + 1);
    }
    if (signal.aborted) return;
    const { pathname, search, hash } = latestLocation.current;
    const next = new URLSearchParams(search);
    next.set('conversationId', result.conversationId);
    next.delete('dashboardId');
    next.delete('shareToken');
    if (result.reportId) next.set('reportId', result.reportId);
    else next.delete('reportId');
    void navigate({ pathname, search: next.toString(), hash }, { replace: true });
  }, [clearReport, fetchReportPreview, loadReportById, navigate, reportState.report]);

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
    setPendingPreview(null);
    setLastResultId(null);
    setChartLayout(null);
    setChartViewChanges({});
    setLastCompletedCharts([]);
    setLastExecutedSql('');
    setLastAnswerText('');
    setSuggestedTitle(null);
    setVisibleColumnsOverride(null);
    setFilterColumn('');
    setFilterValue('');
    setParametersResetKey((key) => key + 1);
    setView('table');
    setNotice('');
  }, [clearReport, resetChat]);

  useEffect(() => {
    const controller = new AbortController();
    setLoadError('');
    const state = location.state as WorkspaceLocationState;
    const initialQuestion = state?.initialQuestion?.trim();

    if (initialQuestion) {
      void navigate(`${location.pathname}${location.search}`, { replace: true, state: null });
      void chat.sendMessage(initialQuestion, urlConversationId || conversationId);
      return chat.cancelStream;
    }

    if (urlConversationId && loadedConversationIdRef.current !== urlConversationId) {
      if (urlReportId && loadedReportIdRef.current === urlReportId) {
        resetChat();
        setConversationTitle(null);
        setConversationId(urlConversationId);
      } else {
        resetConversation(urlConversationId);
      }
      void loadHistory(urlConversationId, controller.signal);
    }

    if (urlReportId && (urlShareToken || loadedReportIdRef.current !== urlReportId)) {
      void loadReportById(urlReportId, controller.signal, urlShareToken)
        .then((loaded) => {
          if (!loaded || controller.signal.aborted) return;
          const originalChat = !urlConversationId && loaded.conversationId;
          if (urlShareToken || originalChat) {
            setParams(
              (current) => {
                const next = new URLSearchParams(current);
                if (originalChat) next.set('conversationId', originalChat);
                next.delete('share');
                return next;
              },
              { replace: true },
            );
          }
        })
        .catch((err) => {
          if (controller.signal.aborted) return;
          if (err instanceof ApiError && err.status === 404) setLoadError('Отчёт удалён или не существует.');
          else if (err instanceof ApiError && err.status === 403 && urlShareToken) {
            setLoadError(err.detail ?? 'Роль или область доступа не позволяет открыть отчёт по этой ссылке.');
          } else setLoadError(err instanceof ApiError ? err.message : 'Не удалось получить данные отчёта.');
        });
    } else if (!urlReportId && loadedReportIdRef.current && !chat.isStreaming) {
      clearReport();
      setPendingPreview(null);
    }

    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [urlConversationId, urlReportId, urlShareToken]);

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

  const activeReport = pendingPreview?.report ?? reportState.report;

  const sourceCharts = useMemo(() => reportCharts(activeReport, lastCompletedCharts), [activeReport, lastCompletedCharts]);
  const { rows: rawRows, columns: allColumns } = useMemo(
    () => reportTable(activeReport, sourceCharts), [activeReport, sourceCharts],
  );

  const visibleColumns: string[] = useMemo(() => {
    if (visibleColumnsOverride) {
      const valid = visibleColumnsOverride.filter((c) => allColumns.includes(c));
      if (valid.length > 0 || allColumns.length === 0) return valid;
    }
    return allColumns;
  }, [allColumns, visibleColumnsOverride]);

  const filteredRows = useMemo(() => filterRows(rawRows, filterColumn, filterValue), [rawRows, filterColumn, filterValue]);
  const savedCharts = useMemo(() => orderCharts(sourceCharts, activeReport?.viewConfig?.chartOrder),
    [sourceCharts, activeReport]);
  const filteredCharts = useMemo(() => savedCharts.map((chart) => filterChart(chart, filterColumn, filterValue)),
    [savedCharts, filterColumn, filterValue]);
  const savedLayout = {
    chartOrder: savedCharts.map(({ id }) => id),
    fullWidthChartIds: activeReport?.viewConfig?.fullWidthChartIds ?? [],
  };
  const layout = chartLayout ?? savedLayout;
  const charts = useMemo(() => orderCharts(filteredCharts, chartLayout?.chartOrder), [filteredCharts, chartLayout]);
  const layoutChanged = hasLayoutChanged(savedLayout, layout);
  const savedChartViews = activeReport?.viewConfig?.chartViews;
  const chartViews = useMemo(() => {
    const views = { ...savedChartViews, ...chartViewChanges };
    return Object.fromEntries(charts.flatMap(({ id }) => Object.hasOwn(views, id) ? [[id, views[id]] as const] : []));
  }, [charts, chartViewChanges, savedChartViews]);
  const chartViewsChanged = Object.entries(chartViews).some(([id, type]) => savedChartViews?.[id] !== type);

  const executedSql = activeReport?.currentSnapshot?.executedSql || activeReport?.executedSql || lastExecutedSql || '';
  const answerText = visibleAnswer(activeReport?.sourceText || lastAnswerText, charts);
  const title =
    reportState.report?.title ??
    reportState.report?.suggestedTitle ??
    suggestedTitle ??
    'Новый отчёт';

  const saved = reportState.report?.status === 'saved';
  const canEdit = reportState.report ? (reportState.report.capabilities?.canEdit ?? true) : true;
  const canRefresh = Boolean(reportState.report?.id)
    && (reportState.report?.capabilities?.canRefresh ?? true)
    && pendingPreview === null;

  const hasUnsavedChanges = useMemo(() => {
    if (!saved || !reportState.report) return false;
    if (pendingPreview !== null || layoutChanged || (canEdit && chartViewsChanged)) return true;

    const savedView = resolveReportView(reportState.report);
    if (toPersistedViewMode(view) !== savedView) return true;

    const savedCols = savedColumns(reportState.report) ?? allColumns;
    if (visibleColumns.length !== savedCols.length || visibleColumns.some((col, idx) => col !== savedCols[idx])) {
      return true;
    }

    const savedFilter = extractFilter(reportState.report);
    return filterColumn !== savedFilter.column || filterValue !== savedFilter.value;
  }, [allColumns, canEdit, chartViewsChanged, filterColumn, filterValue, layoutChanged, pendingPreview, reportState.report, saved, view, visibleColumns]);

  const discardChanges = useCallback(() => {
    const base = reportState.report;
    if (!base) return;
    const baseFilter = extractFilter(base);
    setChartLayout(null);
    setChartViewChanges({});
    setPendingPreview(null);
    setVisibleColumnsOverride(savedColumns(base));
    setFilterColumn(baseFilter.column);
    setFilterValue(baseFilter.value);
    setView(resolveReportView(base));
    setParametersResetKey((key) => key + 1);
    setLastExecutedSql(base.currentSnapshot?.executedSql || base.executedSql || '');
    setLastAnswerText(base.sourceText || '');
    setNotice('Несохранённые изменения отменены.');
  }, [reportState.report]);

  function buildViewConfig(): ReportViewConfig {
    const dataSetId = activeReport?.viewConfig?.dataSetId ?? '';
    const persistedDefaultTab = toPersistedViewMode(view);
    const baseFilters = activeReport?.viewConfig?.filters ?? [];
    const savedFilter = extractFilter(activeReport);
    const filterChanged =
      pendingPreview !== null || filterColumn !== savedFilter.column || filterValue !== savedFilter.value;
    const filters = buildUpdatedFilters(baseFilters, filterColumn, filterValue, filterChanged);
    return {
      dataSetId,
      defaultTab: persistedDefaultTab,
      visibleColumns,
      combinedTable: sourceCharts.length > 1 || undefined,
      filters,
      sorting: activeReport?.viewConfig?.sorting ?? [],
      chartOrder: charts.length > 1 ? layout.chartOrder : activeReport?.viewConfig?.chartOrder,
      fullWidthChartIds: charts.length > 1 ? layout.fullWidthChartIds : undefined,
      chartViews: Object.keys(chartViews).length > 0 ? chartViews : undefined,
    };
  }

  const saveDashboardForReport: typeof saveDashboard = (draft, token, id, version) =>
    reportState.saveDashboardWithReport(draft, token, id, version, buildViewConfig());

  async function saveCurrentReport(newTitle?: string): Promise<boolean> {
    const sentResultId = pendingPreview?.resultId ?? null;
    const ok = await reportState.saveReport({
      title: newTitle ?? title,
      view,
      viewConfig: buildViewConfig(),
      lastResultId,
      pendingResultId: sentResultId,
    });
    if (ok && sentResultId) {
      setPendingPreview((current) => (current?.resultId === sentResultId ? null : current));
    }
    return ok;
  }

  return {
    white,
    conversationId,
    conversationTitle,
    dashboardId: urlReportId || (urlConversationId && params.get('dashboardId') !== 'new')
      ? null : params.get('dashboardId'),
    dashboardShare: params.get('shareToken'),
    ...chat,
    loadError,
    loadingHistory: chat.loadingHistory || Boolean(urlReportId && !reportState.report && !notice),
    report: reportState.report,
    title,
    saved,
    canEdit,
    canRefresh,
    hasUnsavedChanges,
    hasPendingPreview: pendingPreview !== null,
    parametersResetKey,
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
    charts,
    chartViews,
    setChartView: (id: string, type: ChartView) => setChartViewChanges((current) => ({ ...current, [id]: type })),
    fullWidthChartIds: layout.fullWidthChartIds,
    setChartLayout,
    resultKey: reportState.report?.id ?? lastResultId ?? conversationId,
    executedSql,
    answerText,
    truncated:
      Boolean(activeReport?.currentSnapshot?.truncated || sourceCharts.some((chart) => chart.data.truncated)),
    notice,
    setNotice,
    isSaving: reportState.isSaving,
    isRefreshing: reportState.isRefreshing,
    isUpdatingFavorite: reportState.isUpdatingFavorite,
    toggleFavorite: reportState.toggleFavorite,
    startNewChat,
    saveReport: saveCurrentReport,
    saveDashboard: saveDashboardForReport,
    renameReport: reportState.renameReport,
    discardChanges,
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
        charts,
        primaryChartId: sourceCharts[0]?.id,
        onNotice: setNotice,
      }),
  };
}
