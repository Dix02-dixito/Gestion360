import { Type } from '@angular/core';
import { HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { LucideIcon } from '@lucide/angular';
import { ColumnaTabla } from './columna-tabla';
import { Campo, Valores } from './campo';
import { FiltroTabla } from './filtro-tabla';
import { IndicadorVista } from './indicador';
import { ExportarTabla } from './exportacion';
import { FuenteTabla, PaginaResultado } from './pagina-resultado';

export interface Registro {
  id: string;
}
export interface Mantenimiento<T extends Registro> {
  clave: string;
  titulo: string;
  subtitulo?: string;
  singular: string;
  nuevo?: string;
  editar?: string;
  buscar?: string;
  tamano?: number;
  columnas: readonly ColumnaTabla<T>[];
  filtros?: readonly FiltroTabla[];
  campos: readonly Campo[];
  editor?: Type<unknown>;
  editable?: (fila: T) => boolean;
  archivable?: (fila: T) => boolean;
  nombre: (fila: T) => string;
  indicadores?: (pagina: PaginaResultado<T>) => IndicadorVista[];
  listar: FuenteTabla<T>;
  exportar?: ExportarTabla;
  valores?: (fila: T) => Valores;
  guardar: (valores: Valores, original: T | undefined, contexto: HttpContext) => Observable<T>;
  detalle?: (fila: T) => { etiqueta: string; valor: string | number }[];
  archivado?: (fila: T) => boolean;
  archivar?: (fila: T) => Observable<void>;
  restaurar?: (fila: T) => Observable<void>;
  acciones?: readonly {
    etiqueta: string;
    icono: LucideIcon;
    visible?: (fila: T) => boolean;
    ejecutar: (fila: T) => Promise<boolean>;
  }[];
}
export interface AperturaRegistro<T extends Registro> {
  configuracion: Mantenimiento<T>;
  fila?: T;
  editar: boolean;
}
export function estaArchivado<T extends Registro>(config: Mantenimiento<T>, fila: T) {
  return config.archivado?.(fila) ?? ('estado' in fila && fila.estado === 'Archivado');
}
