import { requestJson, requestVoid } from '@/shared/api';
import {
  reportListResponseSchema,
  reportResponseSchema,
  reportSnapshotSchema,
  type ListReportsParams,
  type Report,
  type ReportListResponse,
  type ReportSnapshot,
  type ReportViewConfig,
} from '../model/types';

export async function listReports(
  params: ListReportsParams,
  accessToken: string,
  signal?: AbortSignal,
): Promise<ReportListResponse> {
  const search = new URLSearchParams();
  if (params.scope) search.set('scope', params.scope);
  if (params.query?.trim()) search.set('query', params.query.trim());
  if (params.author) search.set('author', params.author);
  if (params.type) search.set('type', params.type);
  if (params.favorites) search.set('favorites', params.favorites);
  if (params.period) search.set('period', params.period);
  if (params.sort) search.set('sort', params.sort);
  if (params.offset !== undefined) search.set('offset', String(params.offset));
  if (params.limit !== undefined) search.set('limit', String(params.limit));

  const query = search.toString();
  return requestJson(query ? `/api/reports?${query}` : '/api/reports', {
    accessToken,
    signal,
    schema: reportListResponseSchema,
  });
}

export async function addReportFavorite(
  reportId: string,
  accessToken: string,
  signal?: AbortSignal,
): Promise<void> {
  return requestVoid(`/api/reports/${encodeURIComponent(reportId)}/favorite`, {
    method: 'PUT',
    accessToken,
    signal,
  });
}

export async function removeReportFavorite(
  reportId: string,
  accessToken: string,
  signal?: AbortSignal,
): Promise<void> {
  return requestVoid(`/api/reports/${encodeURIComponent(reportId)}/favorite`, {
    method: 'DELETE',
    accessToken,
    signal,
  });
}

export async function createReport(
  payload: { title?: string | null; resultId?: string | null },
  accessToken: string,
  signal?: AbortSignal,
): Promise<Report> {
  return requestJson('/api/reports', {
    method: 'POST',
    body: payload,
    accessToken,
    signal,
    schema: reportResponseSchema,
  });
}

export async function getReport(
  reportId: string,
  accessToken: string,
  signal?: AbortSignal,
): Promise<Report> {
  return requestJson(`/api/reports/${encodeURIComponent(reportId)}`, {
    accessToken,
    signal,
    schema: reportResponseSchema,
  });
}

export async function updateReport(
  reportId: string,
  payload: {
    title?: string | null;
    viewMode?: string | null;
    viewConfig?: ReportViewConfig | null;
    version?: number | null;
    resultId?: string | null;
  },
  accessToken: string,
  signal?: AbortSignal,
): Promise<Report> {
  return requestJson(`/api/reports/${encodeURIComponent(reportId)}`, {
    method: 'PATCH',
    body: payload,
    accessToken,
    signal,
    schema: reportResponseSchema,
  });
}

export async function refreshReport(
  reportId: string,
  accessToken: string,
  signal?: AbortSignal,
): Promise<ReportSnapshot> {
  return requestJson(`/api/reports/${encodeURIComponent(reportId)}/refresh`, {
    method: 'POST',
    accessToken,
    signal,
    schema: reportSnapshotSchema,
  });
}
