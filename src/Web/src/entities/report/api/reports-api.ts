import { requestJson } from '@/shared/api';
import {
  reportResponseSchema,
  reportSnapshotSchema,
  type Report,
  type ReportSnapshot,
  type ReportViewConfig,
} from '../model/types';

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
