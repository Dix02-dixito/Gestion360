import { ChangeDetectionStrategy, Component, computed, inject, signal, viewChild } from '@angular/core';
import {
  LucideCalendarDays,
  LucideCircleCheck,
  LucideClock,
  LucideEye,
  LucideWallet,
} from '@lucide/angular';
import { tap } from 'rxjs';
import { PanelCompraComponent } from '../panel-compra/panel-compra.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ListadoOperacionesComponent } from '@app/compartido/componentes/listado-operaciones/listado-operaciones.component';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { CuentasPorPagarService } from '@app/nucleo/api/api/cuentasPorPagar.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { CuentaPorPagarDto } from '@app/nucleo/api/model/cuentaPorPagarDto';
import { EstadoPorPagar } from '@app/nucleo/api/model/estadoPorPagar';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { consultaPagos, filtroProveedor } from '@app/nucleo/utilidades/abastecimiento';
import { fechas, opciones } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { moneda } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-cuentas-por-pagar',
  imports: [BotonIconoComponent, BotonComponent, ListadoOperacionesComponent],
  templateUrl: './cuentas-por-pagar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CuentasPorPagarComponent {
  private readonly panel = inject(ServicioPanelLateral);
  private readonly modal = inject(ServicioModal);
  private readonly api = inject(CuentasPorPagarService);
  private readonly informes = inject(ExportacionesService);
  private readonly inventario = inject(ServicioInventario);
  readonly proveedores = consultaReactiva(
    () => null,
    () => this.inventario.proveedores(false),
  );
  readonly filtros = computed<FiltroTabla[]>(() => [
    filtroProveedor(this.proveedores.datos() ?? []),
    { clave: 'estado', titulo: 'Todos los estados', opciones: opciones(EstadoPorPagar) },
    ...fechas,
  ]);
  readonly iconos = { ver: LucideEye, pagar: LucideWallet };
  readonly indicadores = signal<IndicadorVista[]>([]);
  readonly columnas: ColumnaTabla<CuentaPorPagarDto>[] = [
    { clave: 'comprobante', titulo: 'Comprobante' },
    { clave: 'proveedor', titulo: 'Proveedor' },
    { clave: 'vencimiento', titulo: 'Vencimiento', tipo: 'fecha', ordenable: true },
    { clave: 'total', titulo: 'Total', tipo: 'moneda', ordenable: true },
    { clave: 'saldoPendiente', titulo: 'Saldo', tipo: 'moneda', ordenable: true },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
  ];
  readonly fuente: FuenteTabla<CuentaPorPagarDto> = (q) =>
    this.api.cuentasPorPagarListar(consultaPagos(q)).pipe(
      tap(({ kpis: k }) =>
        this.indicadores.set([
          { nombre: 'Por pagar', valor: moneda(k.porPagar), icono: LucideWallet },
          { nombre: 'Saldo vencido', valor: moneda(k.vencido), icono: LucideClock, tono: 'peligro' },
          {
            nombre: 'Próximos 7 días',
            valor: moneda(k.proximosSieteDias),
            icono: LucideCalendarDays,
            tono: 'aviso',
          },
          {
            nombre: 'Pagado este mes',
            valor: moneda(k.pagadoMes),
            icono: LucideCircleCheck,
            tono: 'ok',
          },
        ]),
      ),
    );
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesCuentasPorPagar({ ...consultaPagos(q, true), formato }, 'response');
  private readonly lista = viewChild<ListadoOperacionesComponent<CuentaPorPagarDto>>(
    ListadoOperacionesComponent,
  );
  async ver(d: CuentaPorPagarDto) {
    await this.panel.abrir(PanelCompraComponent, d.compraId);
    this.lista()?.recargar();
  }
  async pagar(d: CuentaPorPagarDto) {
    if (await this.modal.pagar(d)) this.lista()?.recargar();
  }
}
