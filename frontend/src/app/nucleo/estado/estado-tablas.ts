import { Injectable } from '@angular/core';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
export type SeleccionTabla = Omit<ConsultaTabla, 'periodo'>;
export function inicialTabla(pageSize: number, opciones: readonly FiltroTabla[]): SeleccionTabla {
  const filtros: Record<string, string> = {};
  for (const f of opciones) if (f.inicial) filtros[f.clave] = f.inicial;
  return { page: 1, pageSize, filtros };
}
@Injectable({ providedIn: 'root' })
export class EstadoTablas {
  private readonly consultas = new Map<string, SeleccionTabla>();
  obtener(clave: string) {
    return this.consultas.get(clave);
  }
  guardar(clave: string, consulta: SeleccionTabla) {
    this.consultas.set(clave, consulta);
  }
  limpiar() {
    this.consultas.clear();
  }
}
