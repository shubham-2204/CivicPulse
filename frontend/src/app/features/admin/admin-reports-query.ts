import {
  readQueryPage,
  readQuerySearchText,
  readQueryText,
  writeQueryPage,
  writeQueryText,
  type QueryParamReader,
} from '../../shared/routing/list-query-params';

export interface AdminReportsQuery {
  status: string;
  categoryId: string;
  q: string;
  page: number;
}

export function parseAdminReportsQuery(params: QueryParamReader): AdminReportsQuery {
  return {
    status: readQueryText(params, 'status'),
    categoryId: readQueryText(params, 'categoryId'),
    q: readQuerySearchText(params),
    page: readQueryPage(params),
  };
}

export function adminReportsQueryParams(query: AdminReportsQuery): Record<string, string> {
  const params: Record<string, string> = {};
  writeQueryText(params, 'status', query.status);
  writeQueryText(params, 'categoryId', query.categoryId);
  writeQueryText(params, 'q', query.q);
  writeQueryPage(params, query.page);
  return params;
}
