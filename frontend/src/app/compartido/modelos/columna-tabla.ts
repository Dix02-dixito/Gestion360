import type { TemplateRef } from '@angular/core';
export interface Celda<T> {
  $implicit: T;
  valor: unknown;
}
export interface ColumnaTabla<T> {
  clave: Extract<keyof T, string>;
  titulo: string;
  tipo?: 'texto' | 'moneda' | 'porcentaje' | 'estado' | 'plantilla' | 'fecha';
  alineacion?: 'izquierda' | 'centro' | 'derecha';
  anchoMinimo?: number;
  ordenable?: boolean | string;
  plantilla?: TemplateRef<Celda<T>>;
  texto?: (fila: T) => string;
}
