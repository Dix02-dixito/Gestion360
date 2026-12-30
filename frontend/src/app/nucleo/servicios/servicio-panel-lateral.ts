import { Injectable, Type, inject } from '@angular/core';
import { ServicioCapas, ContenidoCapa } from './servicio-capas';
@Injectable({ providedIn: 'root' })
export class ServicioPanelLateral {
  private readonly capas = inject(ServicioCapas);
  abrir<D, R>(componente: Type<ContenidoCapa<D, R>>, datos: D) {
    return this.capas.abrir(componente, datos, true);
  }
}
