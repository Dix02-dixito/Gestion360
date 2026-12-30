import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { ChangeDetectionStrategy, Component, computed, inject, output, input } from '@angular/core';
import { LucideEye } from '@lucide/angular';
import { CategoriaFinancieraDto } from '@app/nucleo/api/model/categoriaFinancieraDto';
import { MovimientoDto } from '@app/nucleo/api/model/movimientoDto';
import { OrigenMovimiento } from '@app/nucleo/api/model/origenMovimiento';
import { EstadoMovimiento } from '@app/nucleo/api/model/estadoMovimiento';
import { CajaService } from '@app/nucleo/api/api/caja.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { opciones, fechas } from '@app/nucleo/utilidades/comercio';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';

import { consultaCaja, filtroTipo, origenes } from '@app/nucleo/utilidades/finanzas';
import { DetalleMovimientoComponent } from '../detalle-movimiento/detalle-movimiento.component';

@Component({
  selector: 'g-movimientos-caja',
  imports: [BotonIconoComponent, TablaDatosComponent],
  templateUrl: './movimientos-caja.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MovimientosCajaComponent {
  private readonly api = inject(CajaService);
  private readonly informes = inject(ExportacionesService);
  private readonly panel = inject(ServicioPanelLateral);
  readonly cuentas = input.required<readonly { nombre: string; cuentaId: string }[]>();
  readonly categorias = input<readonly CategoriaFinancieraDto[]>([]);
  readonly clave = input('caja-movimientos');
  readonly cambio = output<void>();
  readonly verIcono = LucideEye;
  readonly columnas: ColumnaTabla<MovimientoDto>[] = [
    { clave: 'fecha', anchoMinimo: 128, titulo: 'Fecha', tipo: 'fecha', ordenable: true },
    { clave: 'descripcion', anchoMinimo: 185, titulo: 'Descripción', ordenable: true },
    { clave: 'cuenta', anchoMinimo: 124, titulo: 'Cuenta' },
    {
      clave: 'categoria',
      titulo: 'Categoría u origen',
      texto: (m) => m.categoria || origenes[m.origen],
    },
    {
      clave: 'tipo',
      titulo: 'Tipo',
      ordenable: true,
      texto: (m) => m.tipo + (m.recurrente ? ' mensual' : ''),
    },
    { clave: 'monto', titulo: 'Monto', tipo: 'moneda', ordenable: true },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
  ];
  readonly filtros = computed<FiltroTabla[]>(() => [
    {
      clave: 'cuentaId',
      titulo: 'Todas las cuentas',
      opciones: this.cuentas().map((c) => ({ valor: c.cuentaId, etiqueta: c.nombre })),
    },
    filtroTipo,
    {
      clave: 'estado',
      titulo: 'Todos los estados',
      opciones: opciones(EstadoMovimiento, (e) => (e === 'Reversion' ? 'Reversión' : e)),
    },
    {
      clave: 'origen',
      titulo: 'Todos los orígenes',
      opciones: opciones(OrigenMovimiento, (v) => origenes[v]).filter(
        (o) => !o.valor.endsWith('Personal'),
      ),
    },
    ...(this.categorias().length
      ? [
          {
            clave: 'categoriaId',
            titulo: 'Todas las categorías',
            opciones: this.categorias().map((c) => ({
              valor: c.id,
              etiqueta: c.nombre + ' · ' + c.tipo,
            })),
          },
        ]
      : []),
    {
      clave: 'recurrente',
      titulo: 'Recurrencia',
      opciones: [
        { valor: 'si', etiqueta: 'Mensual' },
        { valor: 'no', etiqueta: 'Sin programación' },
      ],
    },
    ...fechas,
  ]);
  readonly fuente: FuenteTabla<MovimientoDto> = (q) => this.api.cajaMovimientos(consultaCaja(q));
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesCajaMovimientos({ ...consultaCaja(q, true), formato }, 'response');
  async ver(m: MovimientoDto) {
    if (await this.panel.abrir(DetalleMovimientoComponent, m)) {
      this.cambio.emit();
    }
  }
}
