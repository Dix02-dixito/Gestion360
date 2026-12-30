import type { OpcionSelect } from './opcion-select';
export interface FiltroTabla {
  clave: string;
  titulo: string;
  tipo?: 'selector' | 'fecha' | 'texto';
  opciones?: readonly OpcionSelect[];
  inicial?: string;
}
