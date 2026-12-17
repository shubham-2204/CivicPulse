export interface CatalogueDepartment {
  id: number;
  code: string;
  name: string;
  enabled: boolean;
}

export interface CatalogueCategory {
  id: number;
  code: string;
  name: string;
  departmentId: number;
  targetHours: number;
  iconCode: string;
}

export interface CatalogueView {
  departments: CatalogueDepartment[];
  categories: CatalogueCategory[];
}
