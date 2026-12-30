import { Injectable, signal } from '@angular/core';
function nombre(fecha: Date) {
  const texto = fecha
    .toLocaleDateString('es-PE', { month: 'long', year: 'numeric', timeZone: 'UTC' })
    .replace(' de ', ' ');
  return texto[0].toUpperCase() + texto.slice(1);
}
export function periodos(fecha: Date) {
  const partes = new Intl.DateTimeFormat('es-PE', {
    timeZone: 'America/Lima',
    month: 'numeric',
    year: 'numeric',
  }).formatToParts(fecha);
  const anio = Number(partes.find((p) => p.type === 'year')?.value);
  const mes = Number(partes.find((p) => p.type === 'month')?.value) - 1;
  return [
    { id: 'mes-actual', nombre: nombre(new Date(Date.UTC(anio, mes))) },
    { id: 'mes-anterior', nombre: nombre(new Date(Date.UTC(anio, mes - 1))) },
    { id: 'ultimos-3-meses', nombre: 'Últimos 3 meses' },
    { id: 'ultimos-6-meses', nombre: 'Últimos 6 meses' },
    { id: 'anio', nombre: 'Año ' + anio },
  ] as const;
}
@Injectable({ providedIn: 'root' })
export class EstadoPeriodo {
  readonly opciones = periodos(new Date());
  readonly seleccionado = signal<(typeof this.opciones)[number]>(this.opciones[0]);
}
