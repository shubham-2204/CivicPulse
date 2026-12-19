/**
 * PD-01 URL query syntax for SCR-15, decided by OD-5 (AF-07).
 * Uses status, q, page (0-based, matching API-21).
 */
export interface OfficerWorkQuery {
  status: string;
  q: string;
  page: number;
}

export function parseOfficerWorkQuery(params: {
  get(name: string): string | null;
}): OfficerWorkQuery {
  const status = params.get('status') ?? '';
  const q = params.get('q') ?? '';
  const pageRaw = Number(params.get('page') ?? '0');
  const page = Number.isFinite(pageRaw) && pageRaw >= 0 ? Math.floor(pageRaw) : 0;
  return { status, q, page };
}

export function officerWorkQueryParams(query: OfficerWorkQuery): Record<string, string> {
  const params: Record<string, string> = {};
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
