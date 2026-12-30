import { Component, ChangeDetectionStrategy, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { map, switchMap, of } from 'rxjs';
import {
  LucideDynamicIcon,
  LucideShoppingCart,
  LucideClipboardPlus,
  LucideShoppingBag,
  LucidePackagePlus,
  LucideReceipt,
  LucideDownload,
} from '@lucide/angular';
import { NegocioService } from '@app/nucleo/api/api/negocio.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { indicadores, graficos, listas, tendencia } from './metricas';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ControlSegmentadoComponent } from '@app/compartido/componentes/control-segmentado/control-segmentado.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';

@Component({
  selector: 'g-panel-negocio',
  templateUrl: './panel-negocio.component.html',
  styleUrl: './panel-negocio.component.scss',
  imports: [
    RouterLink,
    LucideDynamicIcon,
    IndicadoresComponent,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    GraficoComponent,
    ElementoListaComponent,
    EstadoConsultaComponent,
    BotonComponent,
    ControlSegmentadoComponent,
    EstadoVacioComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PanelNegocioComponent {
  private readonly api = inject(NegocioService);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly descargar = LucideDownload;
  readonly acciones = [
    { nombre: 'Registrar venta', ruta: '/negocio/punto-venta', icono: LucideShoppingCart },
    { nombre: 'Nuevo pedido', ruta: '/negocio/pedidos/nuevo', icono: LucideClipboardPlus },
    { nombre: 'Registrar compra', ruta: '/negocio/compras/nueva', icono: LucideShoppingBag },
    { nombre: 'Nuevo producto', ruta: '/negocio/productos/nuevo', icono: LucidePackagePlus },
    {
      nombre: 'Registrar gasto',
      ruta: '/negocio/finanzas',
      icono: LucideReceipt,
      parametros: { tipo: 'Egreso' },
    },
  ];
  readonly frecuencia = signal('mensual');
  readonly opciones = [
    { valor: 'mensual', etiqueta: '6 meses' },
    { valor: 'semanal', etiqueta: 'Semanal' },
  ];
  readonly consulta = consultaReactiva(
    () => this.periodo().id,
    (periodo) =>
      this.api.negocioDashboard({ periodo }).pipe(
        switchMap((actual) => {
          const fin = new Date(actual.hastaExclusivo);
          const intervalo =
            periodo === 'mes-anterior'
              ? {
                  desde: new Date(Date.UTC(fin.getUTCFullYear(), fin.getUTCMonth() - 6, 1))
                    .toISOString()
                    .slice(0, 10),
                  hasta: new Date(Date.UTC(fin.getUTCFullYear(), fin.getUTCMonth(), 0))
                    .toISOString()
                    .slice(0, 10),
                }
              : { periodo: 'ultimos-6-meses' };
          const historial =
            periodo === 'ultimos-6-meses' ? of(actual) : this.api.negocioDashboard(intervalo);
          return historial.pipe(
            map((h) => ({
              indicadores: indicadores(actual.kpis),
              graficos: graficos(actual, h),
              listas: listas(actual),
              mensual: tendencia(h.ventasMensuales, 'Ventas'),
              semanal: tendencia(actual.ventasSemanales, 'Ventas'),
            })),
          );
        }),
      ),
  );
  readonly ventas = computed(() =>
    this.frecuencia() === 'mensual' ? this.consulta.datos()?.mensual : this.consulta.datos()?.semanal,
  );
  exportar() {
    const periodo = this.periodo().id;
    void this.exportacion.abrir({
      titulo: 'Dashboard del negocio',
      descargar: (formato) =>
        this.informes.exportacionesNegocioDashboard({ periodo, formato }, 'response'),
    });
  }
}
