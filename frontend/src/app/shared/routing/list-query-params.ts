export interface QueryParamReader {
  get(name: string): string | null;
}

export function readQueryText(params: QueryParamReader, name: string): string {
  return params.get(name) ?? '';
}

export function readQuerySearchText(params: QueryParamReader): string {
  return readQueryText(params, 'q');
}

export function readQueryPage(params: QueryParamReader): number {
  const pageRaw = Number(params.get('page') ?? '0');
  return Number.isFinite(pageRaw) && pageRaw >= 0 ? Math.floor(pageRaw) : 0;
}

export function writeQueryText(params: Record<string, string>, name: string, value: string): void {
  if (value) {
    params[name] = value;
  }
}

export function writeQueryPage(params: Record<string, string>, page: number): void {
  if (page > 0) {
    params['page'] = String(page);
  }
}
