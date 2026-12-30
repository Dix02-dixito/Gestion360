import type { LucideIcon } from '@lucide/angular';
import type { Tono } from './opcion-select';
export interface IndicadorVista {
  nombre: string;
  valor: string | number;
  icono: LucideIcon;
  tono?: Tono;
  variacion?: number | null;
  inverso?: boolean;
  detalle?: string;
}
