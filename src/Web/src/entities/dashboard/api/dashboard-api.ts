import { z } from 'zod';
import { requestJson, requestVoid } from '@/shared/api';
import { dashboardSchema, sourceSchema, summarySchema, type DashboardDraft } from '../model/dashboard';

const base = '/api/dashboards';
const path = (id: string) => `${base}/${encodeURIComponent(id)}`;

export function listDashboards(conversationId: string, accessToken: string, signal?: AbortSignal) {
  const params = new URLSearchParams({ conversationId });
  return requestJson(`${base}?${params}`, { schema: summarySchema.array(), accessToken, signal });
}

export function loadLibrary(conversationId: string, accessToken: string, signal?: AbortSignal) {
  return requestJson(`${base}/library/${encodeURIComponent(conversationId)}`, {
    schema: sourceSchema.array(), accessToken, signal,
  });
}

export function getDashboard(id: string, accessToken: string, shareToken?: string | null, signal?: AbortSignal) {
  const params = shareToken ? '?' + new URLSearchParams({ shareToken }) : '';
  return requestJson(path(id) + params, { schema: dashboardSchema, accessToken, signal });
}

export function saveDashboard(draft: DashboardDraft, accessToken: string, id?: string, version?: number) {
  return requestJson(id ? path(id) : base, {
    method: id ? 'PUT' : 'POST',
    schema: dashboardSchema,
    accessToken,
    body: { ...draft, version },
  });
}

export function refreshDashboard(id: string, accessToken: string) {
  return requestJson(`${path(id)}/refresh`, { method: 'POST', accessToken, schema: dashboardSchema });
}

export function removeDashboard(id: string, accessToken: string) {
  return requestVoid(path(id), { method: 'DELETE', accessToken });
}

export function shareDashboard(id: string, accessToken: string) {
  return requestJson(`${path(id)}/share`, { method: 'POST', accessToken, schema: z.object({ token: z.string() }) });
}

export function revokeDashboardLink(id: string, accessToken: string) {
  return requestVoid(`${path(id)}/share`, { method: 'DELETE', accessToken });
}
