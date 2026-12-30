import { ChangeDetectionStrategy, Component, computed, inject, viewChild } from '@angular/core';
import { LucideEye, LucidePaperclip } from '@lucide/angular';
import { PanelCompraComponent } from '../panel-compra/panel-compra.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { ListadoOperacionesComponent } from '@app/compartido/componentes/listado-operaciones/listado-operaciones.component';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { ComprasService } from '@app/nucleo/api/api/compras.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { CompraResumenDto } from '@app/nucleo/api/model/compraResumenDto';
import { EstadoCompra } from '@app/nucleo/api/model/estadoCompra';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import {
  condicionTexto,
  condiciones,
  consultaCompras,
  filtroProveedor,
} from '@app/nucleo/utilidades/abastecimiento';
import { fechas, opciones } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';

@Component({
  selector: 'g-historial-compras',
  imports: [BotonIconoComponent, ListadoOperacionesComponent],
  templateUrl: './historial-compras.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HistorialComprasComponent {
  private readonly panel = inject(ServicioPanelLateral);
  private readonly api = inject(ComprasService);
  private readonly informes = inject(ExportacionesService);
  private readonly inventario = inject(ServicioInventario);
  readonly proveedores = consultaReactiva(
    () => null,
    () => this.inventario.proveedores(false),
  );
  readonly filtros = computed<FiltroTabla[]>(() => [
    filtroProveedor(this.proveedores.datos() ?? []),
    { clave: 'condicion', titulo: 'Todas las condiciones', opciones: condiciones },
    { clave: 'estado', titulo: 'Todos los estados', opciones: opciones(EstadoCompra) },
    ...fechas,
  ]);
  readonly iconos = { ver: LucideEye, archivo: LucidePaperclip };
  readonly columnas: ColumnaTabla<CompraResumenDto>[] = [
    { clave: 'comprobante', titulo: 'Comprobante', ordenable: true },
    { clave: 'proveedor', titulo: 'Proveedor', ordenable: true },
    { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
    { clave: 'condicion', titulo: 'Condición', texto: (c) => condicionTexto(c.condicion) },
    { clave: 'total', titulo: 'Total', tipo: 'moneda', ordenable: true },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
  ];
  readonly fuente: FuenteTabla<CompraResumenDto> = (q) => this.api.comprasListar(consultaCompras(q));
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesCompras({ ...consultaCompras(q, true), formato }, 'response');
  private readonly lista = viewChild<ListadoOperacionesComponent<CompraResumenDto>>(
    ListadoOperacionesComponent,
  );
  async ver(c: CompraResumenDto) {
    await this.panel.abrir(PanelCompraComponent, c.id);
    this.lista()?.recargar();
  }
}
