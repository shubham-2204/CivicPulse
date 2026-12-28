import {
  readQueryPage,
  readQuerySearchText,
  readQueryText,
  writeQueryPage,
  writeQueryText,
  type QueryParamReader,
} from '../../shared/routing/list-query-params';

export type MyReportsTab = 'active' | 'deleted';

export interface MyReportsQuery {
  tab: MyReportsTab;
  status: string;
  q: string;
  page: number;
}

export function parseMyReportsQuery(params: QueryParamReader): MyReportsQuery {
  const tabRaw = (params.get('tab') ?? 'active').toLowerCase();
  const tab: MyReportsTab = tabRaw === 'deleted' ? 'deleted' : 'active';
  return {
    tab,
    status: readQueryText(params, 'status'),
    q: readQuerySearchText(params),
    page: readQueryPage(params),
  };
}

export function myReportsQueryParams(query: MyReportsQuery): Record<string, string> {
  const params: Record<string, string> = {};
  if (query.tab !== 'active') {
    params['tab'] = query.tab;
  }
  writeQueryText(params, 'status', query.status);
  writeQueryText(params, 'q', query.q);
  writeQueryPage(params, query.page);
  return params;
}
