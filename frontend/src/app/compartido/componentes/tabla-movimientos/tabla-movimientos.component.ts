import { of } from 'rxjs';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  TemplateRef,
  viewChild,
  computed,
} from '@angular/core';
import { InventarioService } from '@app/nucleo/api/api/inventario.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { MovimientoStockDto } from '@app/nucleo/api/model/movimientoStockDto';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { tiposMovimiento, consultaMovimientos } from '@app/nucleo/utilidades/inventario';
import { PaginaResultado, FuenteTabla } from '../../modelos/pagina-resultado';
import { FiltroTabla } from '../../modelos/filtro-tabla';
import { ExportarTabla } from '../../modelos/exportacion';
import { Celda, ColumnaTabla } from '../../modelos/columna-tabla';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { PanelMovimientoComponent } from '@app/compartido/componentes/panel-movimiento/panel-movimiento.component';
@Component({
  selector: 'g-tabla-movimientos',
  imports: [TablaDatosComponent],
  templateUrl: './tabla-movimientos.component.html',
  styleUrl: './tabla-movimientos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TablaMovimientosComponent {
  readonly productoId = input<string>();
  readonly inicial = input<PaginaResultado<MovimientoStockDto>>();
  private readonly api = inject(InventarioService);
  private readonly informes = inject(ExportacionesService);
  private readonly panel = inject(ServicioPanelLateral);
  private readonly cantidad = viewChild<TemplateRef<Celda<MovimientoStockDto>>>('cantidad');
  readonly columnas = computed<ColumnaTabla<MovimientoStockDto>[]>(() => {
    const columnas: ColumnaTabla<MovimientoStockDto>[] = [
      { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
      { clave: 'tipo', titulo: 'Movimiento', texto: (m) => tiposMovimiento[m.tipo], ordenable: true },
      {
        clave: 'cantidad',
        titulo: 'Cantidad',
        alineacion: 'derecha',
        ordenable: true,
        tipo: 'plantilla',
        plantilla: this.cantidad(),
      },
      { clave: 'stockResultante', titulo: 'Saldo', alineacion: 'derecha' },
      { clave: 'costoUnitario', titulo: 'Costo unitario', tipo: 'moneda' },
      {
        clave: 'referenciaId',
        titulo: 'Referencia',
        texto: (m) => '#' + m.referenciaId.slice(0, 8).toUpperCase(),
      },
    ];
    if (!this.productoId()) columnas.splice(1, 0, { clave: 'nombre', titulo: 'Producto o insumo' });
    return columnas;
  });
  readonly filtros: FiltroTabla[] = [
    {
      clave: 'tipo',
      titulo: 'Todos los movimientos',
      opciones: Object.entries(tiposMovimiento).map(([valor, etiqueta]) => ({ valor, etiqueta })),
    },
    { clave: 'desde', titulo: 'Desde', tipo: 'fecha' },
    { clave: 'hasta', titulo: 'Hasta', tipo: 'fecha' },
  ];
  readonly fuente = computed<FuenteTabla<MovimientoStockDto>>(() => {
    const id = this.productoId(),
      inicial = this.inicial();
    return (q) =>
      inicial &&
      q.page === 1 &&
      q.pageSize === inicial.pageSize &&
      !q.search &&
      !q.sortBy &&
      !Object.values(q.filtros).some(Boolean)
        ? of(inicial)
        : this.api.inventarioMovimientos(consultaMovimientos(q, id));
  });
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesInventarioMovimientos(
      { ...consultaMovimientos(q, this.productoId(), true), formato },
      'response',
    );
  ver(movimiento: MovimientoStockDto) {
    void this.panel.abrir(PanelMovimientoComponent, movimiento);
  }
}
