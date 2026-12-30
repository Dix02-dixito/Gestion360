import { Injectable, Type, inject } from '@angular/core';
import { ServicioCapas, ContenidoCapa } from './servicio-capas';
import { Confirmacion } from '@app/compartido/modelos/confirmacion';
import { Operacion, ResultadoOperacion } from '@app/compartido/modelos/operacion';
import { ModalConfirmacionComponent } from '@app/compartido/componentes/modal-confirmacion/modal-confirmacion.component';
import type { DeudaDto } from '../api/model/deudaDto';
import type { CuentaPorPagarDto } from '../api/model/cuentaPorPagarDto';
@Injectable({ providedIn: 'root' })
export class ServicioModal {
  private readonly capas = inject(ServicioCapas);
  abrir<D, R>(componente: Type<ContenidoCapa<D, R>>, datos: D) {
    return this.capas.abrir(componente, datos, false);
  }
  async confirmar(datos: Confirmacion): Promise<boolean> {
    return (await this.abrir(ModalConfirmacionComponent, datos)) === true;
  }
  private async operacion(datos: Operacion) {
    const { ModalOperacionComponent } =
      await import('@app/compartido/componentes/modal-operacion/modal-operacion.component');
    return this.abrir<Operacion, ResultadoOperacion>(ModalOperacionComponent, datos);
  }
  async cobrar(deuda: DeudaDto) {
    const respuesta = await this.operacion({ tipo: 'cobro', deuda });
    return respuesta && 'metodo' in respuesta ? respuesta : undefined;
  }
  async pagar(deuda: CuentaPorPagarDto) {
    const respuesta = await this.operacion({ tipo: 'pago', deuda });
    return respuesta && 'cuentaPorPagarId' in respuesta ? respuesta : undefined;
  }
}
