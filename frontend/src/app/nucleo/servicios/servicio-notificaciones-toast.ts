import { Injectable, signal } from '@angular/core';
interface Aviso {
  id: number;
  mensaje: string;
  tono: 'ok' | 'peligro';
}
@Injectable({ providedIn: 'root' })
export class ServicioNotificacionesToast {
  private secuencia = 0;
  readonly avisos = signal<Aviso[]>([]);
  mostrar(mensaje: string, tono: Aviso['tono'] = 'ok') {
    if (this.avisos().some((a) => a.mensaje === mensaje)) return;
    const id = ++this.secuencia;
    this.avisos.update((actual) => [...actual.slice(-2), { id, mensaje, tono }]);
    setTimeout(() => this.cerrar(id), 3200);
  }
  cerrar(id: number) {
    this.avisos.update((actual) => actual.filter((a) => a.id !== id));
  }
}
