import { Injectable, inject } from '@angular/core';
import { ServicioCapas } from './servicio-capas';
import { Informe } from '@app/compartido/modelos/exportacion';
import { ModalExportarComponent } from '@app/compartido/componentes/modal-exportar/modal-exportar.component';
@Injectable({ providedIn: 'root' })
export class ServicioExportacion {
  private readonly capas = inject(ServicioCapas);
  abrir(informe: Informe) {
    return this.capas.abrir(ModalExportarComponent, informe, false);
  }
}
