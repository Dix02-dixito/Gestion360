import { Component, ChangeDetectionStrategy, inject } from '@angular/core';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { map, of, switchMap, Observable } from 'rxjs';
import { LucideArrowRight, LucideWallet } from '@lucide/angular';
import { PedidoDto } from '@app/nucleo/api/model/pedidoDto';
import { VentaDto } from '@app/nucleo/api/model/ventaDto';
import { VentasService } from '@app/nucleo/api/api/ventas.service';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { ServicioPedidos } from '@app/nucleo/servicios/servicio-pedidos';
import { PanelVentaComponent } from '@app/compartido/componentes/panel-venta/panel-venta.component';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import {
  nombreEstado,
  siguiente,
  deuda,
  fechaHora,
  etiquetaCanal,
} from '@app/nucleo/utilidades/comercio';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { LineaTiempoComponent } from '@app/compartido/componentes/linea-tiempo/linea-tiempo.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { PagosDocumentoComponent } from '@app/compartido/componentes/pagos-documento/pagos-documento.component';
import { LineasDocumentoComponent } from '@app/compartido/componentes/lineas-documento/lineas-documento.component';
@Component({
  providers: [ServicioPedidos],
  selector: 'g-detalle-pedido',
  imports: [
    RouterLink,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    LineaTiempoComponent,
    BotonComponent,
    AlertaComponent,
    EstadoConsultaComponent,
    ListaDetalleComponent,
    InsigniaEstadoComponent,
    PagosDocumentoComponent,
    LineasDocumentoComponent,
  ],
  templateUrl: './detalle-pedido.component.html',
  styleUrl: './detalle-pedido.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DetallePedidoComponent {
  readonly servicio = inject(ServicioPedidos);
  private readonly ventas = inject(VentasService);
  private readonly modal = inject(ServicioModal);
  private readonly panel = inject(ServicioPanelLateral);
  private readonly ruta = inject(ActivatedRoute);
  private readonly id = toSignal(this.ruta.paramMap.pipe(map((m) => m.get('id')!)), {
    requireSync: true,
  });
  readonly iconos = { siguiente: LucideArrowRight, cobro: LucideWallet };
  readonly dinero = moneda;
  readonly consulta = consultaReactiva(this.id, (id) =>
    this.servicio.api.pedidosObtener({ id }).pipe(
      switchMap((p) => {
        const venta: Observable<VentaDto | null> = p.ventaId
          ? this.ventas.ventasObtener({ id: p.ventaId })
          : of(null);
        const paso = siguiente[p.estado];
        return venta.pipe(
          map((v) => ({
            p,
            venta: v,
            accion:
              paso === 'Entregado' ? 'Entregar pedido' : paso ? 'Pasar a ' + nombreEstado[paso] : '',
            saldo: v?.saldoPendiente ?? p.saldoPendiente,
            cancelado: p.estado === 'Cancelado' || v?.estado === 'Anulada',
            informacion: [
              { etiqueta: 'Cliente', valor: p.cliente },
              { etiqueta: 'Canal', valor: etiquetaCanal(p.canal) },
              { etiqueta: 'Registrado', valor: fechaHora(p.fecha) },
              { etiqueta: 'Entrega', valor: fechaHora(p.fechaEntrega) },
              { etiqueta: 'Anticipo', valor: moneda(p.anticipo) },
              { etiqueta: 'Notas', valor: p.notas || '—' },
            ],
            eventos: p.historial.map((h) => ({
              id: h.estado,
              titulo: nombreEstado[h.estado],
              fecha: fechaHora(h.fecha),
              detalle: h.observacion ?? undefined,
            })),
          })),
        );
      }),
    ),
  );
  async avanzar(p: PedidoDto) {
    if ((await this.servicio.avanzar(p)) || this.servicio.error()) this.consulta.recargar();
  }
  async cancelar(p: PedidoDto) {
    if ((await this.servicio.cancelar(p)) || this.servicio.error()) this.consulta.recargar();
  }
  async cobrar(p: PedidoDto | VentaDto) {
    if (await this.modal.cobrar(deuda(p))) this.consulta.recargar();
  }
  async verVenta(id: string) {
    await this.panel.abrir(PanelVentaComponent, id);
    this.consulta.recargar();
  }
}
