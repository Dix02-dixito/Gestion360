import type { Observable } from 'rxjs';
export interface PaginaResultado<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}
export interface ConsultaTabla {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  sortDir?: 'asc' | 'desc';
  filtros: Readonly<Record<string, string>>;
  periodo: string;
}
export type FuenteTabla<T> = (consulta: ConsultaTabla) => Observable<PaginaResultado<T>>;
