/**
 * PD-01 provisional URL query syntax for SCR-12 (AF-07 / IMP-032 still open).
 * Uses status, categoryId, q, page (0-based, matching API-22).
 * Never treat as approved product behaviour until the owner confirms PD-01.
 */
export interface AdminReportsQuery {
  status: string;
  categoryId: string;
  q: string;
  page: number;
}

export function parseAdminReportsQuery(params: {
  get(name: string): string | null;
}): AdminReportsQuery {
  const status = params.get('status') ?? '';
  const categoryId = params.get('categoryId') ?? '';
  const q = params.get('q') ?? '';
  const pageRaw = Number(params.get('page') ?? '0');
  const page = Number.isFinite(pageRaw) && pageRaw >= 0 ? Math.floor(pageRaw) : 0;
  return { status, categoryId, q, page };
}

export function adminReportsQueryParams(query: AdminReportsQuery): Record<string, string> {
  const params: Record<string, string> = {};
  if (query.status) {
    params['status'] = query.status;
  }
  if (query.categoryId) {
    params['categoryId'] = query.categoryId;
  }
  if (query.q) {
    params['q'] = query.q;
  }
  if (query.page > 0) {
    params['page'] = String(query.page);
  }
  return params;
}
