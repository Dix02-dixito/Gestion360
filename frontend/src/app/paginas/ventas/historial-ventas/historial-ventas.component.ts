import { Component, ChangeDetectionStrategy, inject, computed, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  LucideDynamicIcon,
  LucidePlus,
  LucideEye,
  LucideDownload,
  LucideWallet,
  LucideClock,
  LucideShoppingBag,
  LucideReceipt,
} from '@lucide/angular';
import { VentaResumenDto } from '@app/nucleo/api/model/ventaResumenDto';
import { EstadoVenta } from '@app/nucleo/api/model/estadoVenta';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { PanelVentaComponent } from '@app/compartido/componentes/panel-venta/panel-venta.component';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { tap } from 'rxjs';
import { Accion } from '@app/nucleo/utilidades/accion';
import { consultaVentas, fechas, metodos, opciones } from '@app/nucleo/utilidades/comercio';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
@Component({
  selector: 'g-historial-ventas',
  imports: [
    LucideDynamicIcon,
    RouterLink,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    TablaDatosComponent,
    IndicadoresComponent,
    BotonIconoComponent,
    BotonComponent,
    AlertaComponent,
  ],
  templateUrl: './historial-ventas.component.html',
  styleUrl: './historial-ventas.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HistorialVentasComponent {
  private readonly panel = inject(ServicioPanelLateral);
  private readonly servicio = inject(ServicioComercio);
  private readonly informes = inject(ExportacionesService);
  readonly cliente = consultaReactiva(
    () => null,
    () => this.servicio.filtroClientes(),
  );
  readonly indicadores = signal<IndicadorVista[]>([]);
  readonly recibo = new Accion();
  readonly iconos = { nuevo: LucidePlus, ver: LucideEye, descargar: LucideDownload };
  readonly filtros = computed<FiltroTabla[]>(() => {
    const c = this.cliente.datos();
    return [
      { clave: 'metodo', titulo: 'Todos los métodos', opciones: metodos },
      { clave: 'estado', titulo: 'Todos los estados', opciones: opciones(EstadoVenta) },
      ...(c ? [c] : []),
      ...fechas,
    ];
  });
  readonly columnas: ColumnaTabla<VentaResumenDto>[] = [
    { clave: 'numero', titulo: 'Venta', ordenable: true },
    { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
    { clave: 'cliente', titulo: 'Cliente' },
    { clave: 'metodo', titulo: 'Método' },
    { clave: 'total', titulo: 'Total', tipo: 'moneda', ordenable: true },
    { clave: 'saldoPendiente', titulo: 'Por cobrar', tipo: 'moneda', ordenable: true },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
  ];
  readonly fuente: FuenteTabla<VentaResumenDto> = (q) =>
    this.servicio.ventas.ventasListar(consultaVentas(q)).pipe(
      tap(({ kpis: k }) =>
        this.indicadores.set([
          { nombre: 'Ventas', valor: k.cantidad, icono: LucideShoppingBag, detalle: 'Sin anuladas' },
          { nombre: 'Monto vendido', valor: moneda(k.monto), icono: LucideWallet, tono: 'ok' },
          { nombre: 'Ticket promedio', valor: moneda(k.ticketPromedio), icono: LucideReceipt },
          { nombre: 'Por cobrar', valor: moneda(k.porCobrar), icono: LucideClock, tono: 'aviso' },
        ]),
      ),
    );
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesVentas({ ...consultaVentas(q, true), formato }, 'response');
  async ver(v: VentaResumenDto) {
    await this.panel.abrir(PanelVentaComponent, v.id);
    this.recargar();
  }
  descargar(v: VentaResumenDto) {
    this.servicio.comprobante(this.recibo, v);
  }
  private readonly listado = viewChild<TablaDatosComponent<VentaResumenDto>>(TablaDatosComponent);
  readonly recargar = () => this.listado()?.recargar();
}
