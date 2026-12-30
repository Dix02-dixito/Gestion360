import { moneda } from '@app/nucleo/utilidades/formatos';
import { Component, ChangeDetectionStrategy, inject, computed, viewChild } from '@angular/core';
import { ActivatedRoute, RouterLink, Router } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';
import {
  LucideDynamicIcon,
  LucidePlus,
  LucideEye,
  LucideArchive,
  LucideArchiveRestore,
} from '@lucide/angular';
import { PedidoResumenDto } from '@app/nucleo/api/model/pedidoResumenDto';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ServicioPedidos } from '@app/nucleo/servicios/servicio-pedidos';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import {
  consultaPedidos,
  fechas,
  filtroArchivo,
  filtroPedido,
  filtroCanal,
  etiquetaCanal,
  siguiente,
} from '@app/nucleo/utilidades/comercio';
import { TableroPedidosComponent } from '../tablero-pedidos/tablero-pedidos.component';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { ControlSegmentadoComponent } from '@app/compartido/componentes/control-segmentado/control-segmentado.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
@Component({
  providers: [ServicioPedidos],
  selector: 'g-pedidos',
  imports: [
    LucideDynamicIcon,
    RouterLink,
    TableroPedidosComponent,
    EncabezadoPaginaComponent,
    ControlSegmentadoComponent,
    TablaDatosComponent,
    TarjetaComponent,
    BotonIconoComponent,
    AlertaComponent,
    BotonComponent,
  ],
  templateUrl: './pedidos.component.html',
  styleUrl: './pedidos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PedidosComponent {
  private readonly ruta = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly informes = inject(ExportacionesService);
  private readonly comercio = inject(ServicioComercio);
  readonly servicio = inject(ServicioPedidos);
  readonly cliente = consultaReactiva(
    () => null,
    () => this.comercio.filtroClientes(),
  );
  readonly vista = toSignal(
    this.ruta.queryParamMap.pipe(map((p) => (p.get('vista') === 'tabla' ? 'tabla' : 'tablero'))),
    { requireSync: true },
  );
  readonly opciones = [
    { valor: 'tablero', etiqueta: 'Tablero' },
    { valor: 'tabla', etiqueta: 'Tabla' },
  ];
  readonly iconos = {
    nuevo: LucidePlus,
    ver: LucideEye,
    archivar: LucideArchive,
    restaurar: LucideArchiveRestore,
  };
  readonly cerrado = (p: PedidoResumenDto) => !siguiente[p.estado];
  private readonly tabla = viewChild<TablaDatosComponent<PedidoResumenDto>>(TablaDatosComponent);
  readonly archivados = computed(() => this.tabla()?.consulta().filtros['archivados'] === 'si');
  readonly comunes = computed(() => {
    const c = this.cliente.datos();
    return [filtroCanal, ...(c ? [c] : []), ...fechas];
  });
  readonly filtros = computed(() => [filtroPedido, ...this.comunes(), filtroArchivo]);
  readonly columnas: ColumnaTabla<PedidoResumenDto>[] = [
    { clave: 'numero', titulo: 'Pedido', ordenable: true },
    { clave: 'cliente', titulo: 'Cliente' },
    { clave: 'canal', titulo: 'Canal', texto: (p) => etiquetaCanal(p.canal) },
    { clave: 'fechaEntrega', titulo: 'Entrega', tipo: 'fecha', ordenable: true },
    { clave: 'total', titulo: 'Total', tipo: 'moneda', ordenable: true },
    {
      clave: 'saldoPendiente',
      titulo: 'Por cobrar',
      tipo: 'moneda',
      texto: (p) =>
        p.estado === 'Cancelado' || p.estado === 'Entregado' ? '—' : moneda(p.saldoPendiente),
    },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
  ];
  readonly fuente: FuenteTabla<PedidoResumenDto> = (q) =>
    this.servicio.api.pedidosListar(consultaPedidos(q));
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesPedidos({ ...consultaPedidos(q, true), formato }, 'response');
  cambiar(vista: string) {
    this.servicio.error.set('');
    void this.router.navigate([], {
      relativeTo: this.ruta,
      queryParams: { vista },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
  ver(p: PedidoResumenDto) {
    if (!this.archivados())
      void this.router.navigate(['/negocio/pedidos', p.id], { queryParams: { vista: 'tabla' } });
  }
  async archivo(p: PedidoResumenDto) {
    if (await this.servicio.archivo(p, this.archivados())) this.tabla()?.recargar();
  }
}
