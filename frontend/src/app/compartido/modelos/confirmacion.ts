import type { LucideIcon } from '@lucide/angular';
export interface Confirmacion {
  titulo: string;
  texto: string;
  icono?: LucideIcon;
  confirmar?: string;
  cancelar?: string;
  peligro?: boolean;
}
