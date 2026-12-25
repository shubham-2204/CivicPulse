import {
  readQueryPage,
  readQuerySearchText,
  readQueryText,
  writeQueryPage,
  writeQueryText,
  type QueryParamReader,
} from '../../shared/routing/list-query-params';

export interface OfficerWorkQuery {
  status: string;
  q: string;
  page: number;
}

export function parseOfficerWorkQuery(params: QueryParamReader): OfficerWorkQuery {
  return {
    status: readQueryText(params, 'status'),
    q: readQuerySearchText(params),
    page: readQueryPage(params),
  };
}

export function officerWorkQueryParams(query: OfficerWorkQuery): Record<string, string> {
  const params: Record<string, string> = {};
  writeQueryText(params, 'status', query.status);
  writeQueryText(params, 'q', query.q);
  writeQueryPage(params, query.page);
  return params;
}
