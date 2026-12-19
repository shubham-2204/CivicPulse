/**
 * PD-01 URL query syntax for SCR-07, decided by OD-5 (AF-07).
 * Uses tab=active|deleted, status, q, page (0-based, matching API-19/20).
 */
export type ReportsTab = 'active' | 'deleted';

export interface ReportsQuery {
  tab: ReportsTab;
  status: string;
  q: string;
  page: number;
}

export function parseReportsQuery(params: { get(name: string): string | null }): ReportsQuery {
  const tabRaw = (params.get('tab') ?? 'active').toLowerCase();
  const tab: ReportsTab = tabRaw === 'deleted' ? 'deleted' : 'active';
  const status = params.get('status') ?? '';
  const q = params.get('q') ?? '';
  const pageRaw = Number(params.get('page') ?? '0');
  const page = Number.isFinite(pageRaw) && pageRaw >= 0 ? Math.floor(pageRaw) : 0;
  return { tab, status, q, page };
}

export function reportsQueryParams(query: ReportsQuery): Record<string, string> {
  const params: Record<string, string> = {};
  if (query.tab !== 'active') {
    params['tab'] = query.tab;
  }
  if (query.status) {
    params['status'] = query.status;
  }
  if (query.q) {
    params['q'] = query.q;
  }
  if (query.page > 0) {
    params['page'] = String(query.page);
  }
  return params;
}
