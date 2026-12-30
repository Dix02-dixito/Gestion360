import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { PedidosService } from '@app/nucleo/api/api/pedidos.service';
import { PedidoResumenDto } from '@app/nucleo/api/model/pedidoResumenDto';
import { PedidoDto } from '@app/nucleo/api/model/pedidoDto';
import { ServicioModal } from './servicio-modal';
import { ServicioNotificacionesToast } from './servicio-notificaciones-toast';
import { nombreEstado, siguiente } from '../utilidades/comercio';
import { moneda } from '../utilidades/formatos';
import { mensajeError } from '../autenticacion/interceptor-errores';

@Injectable()
export class ServicioPedidos {
  readonly api = inject(PedidosService);
  private readonly modal = inject(ServicioModal);
  private readonly avisos = inject(ServicioNotificacionesToast);
  readonly ocupada = signal(false);
  readonly error = signal('');
  private async ejecutar<T>(operacion: () => Promise<T | undefined>) {
    if (this.ocupada()) return;
    this.ocupada.set(true);
    this.error.set('');
    try {
      return await operacion();
    } catch (e) {
      this.error.set(mensajeError(e));
      return undefined;
    } finally {
      this.ocupada.set(false);
    }
  }
  avanzar(p: PedidoResumenDto) {
    return this.ejecutar(async () => {
      const estado = siguiente[p.estado];
      if (!estado) return;
      if (
        estado === 'Entregado' &&
        !(await this.modal.confirmar({
          titulo: 'Entregar pedido',
          texto:
            'Se generará la venta y se descontará el stock de ' +
            p.numero +
            '. ' +
            (p.saldoPendiente
              ? 'Quedarán ' + moneda(p.saldoPendiente) + ' por cobrar si el negocio permite crédito.'
              : 'El pedido está pagado.'),
          confirmar: 'Entregar',
        }))
      )
        return;
      const actualizado = await firstValueFrom(
        this.api.pedidosCambiarEstado({
          id: p.id,
          estadoPedidoInput: { estado, rowVersion: p.rowVersion },
        }),
      );
      this.avisos.mostrar('Pedido ' + p.numero + ' · ' + nombreEstado[actualizado.estado] + '.');
      return actualizado;
    });
  }
  cancelar(p: PedidoDto) {
    return this.ejecutar(async () => {
      const pagado = p.total - p.saldoPendiente;
      if (
        !siguiente[p.estado] ||
        !(await this.modal.confirmar({
          titulo: 'Cancelar pedido',
          texto:
            '¿Quieres cancelar ' +
            p.numero +
            '? ' +
            (pagado > 0
              ? 'Se generará una devolución pendiente por ' + moneda(pagado) + '.'
              : 'Se conservará su historial.'),
          confirmar: 'Cancelar pedido',
          peligro: true,
        }))
      )
        return;
      const actualizado = await firstValueFrom(this.api.pedidosCancelar({ id: p.id }));
      this.avisos.mostrar('Pedido cancelado.' + (pagado > 0 ? ' Revisa la devolución pendiente.' : ''));
      return actualizado;
    });
  }
  archivo(p: PedidoResumenDto, restaurar: boolean) {
    return this.ejecutar(async () => {
      const verbo = restaurar ? 'Restaurar' : 'Archivar';
      if (
        !(await this.modal.confirmar({
          titulo: verbo + ' pedido',
          texto: '¿Quieres ' + verbo.toLowerCase() + ' ' + p.numero + '?',
          confirmar: verbo,
          peligro: !restaurar,
        }))
      )
        return;
      await firstValueFrom(
        restaurar ? this.api.pedidosRestaurar({ id: p.id }) : this.api.pedidosArchivar({ id: p.id }),
      );
      this.avisos.mostrar(restaurar ? 'Pedido restaurado.' : 'Pedido archivado.');
      return true;
    });
  }
}
