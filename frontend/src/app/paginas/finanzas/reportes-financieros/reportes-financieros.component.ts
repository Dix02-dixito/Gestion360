import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import {
  LucideDownload,
  LucideShoppingBag,
  LucideWallet,
  LucideTrendingUp,
  LucidePercent,
} from '@lucide/angular';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ReportesService } from '@app/nucleo/api/api/reportes.service';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { Informe } from '@app/compartido/modelos/exportacion';
import { consultaReactiva, todasLasPaginas } from '@app/nucleo/utilidades/consulta';
import { etiquetaPeriodo } from '@app/nucleo/utilidades/inventario';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';

import { forkJoin } from 'rxjs';
type Reporte = 'completo' | 'estado' | 'comparativo' | 'margen' | 'metodos';

@Component({
  selector: 'g-reportes-financieros',
  imports: [
    EncabezadoPaginaComponent,
    BotonComponent,
    IndicadoresComponent,
    TarjetaComponent,
    BotonIconoComponent,
    GraficoComponent,
    ElementoListaComponent,
    EstadoVacioComponent,
    EstadoConsultaComponent,
  ],
  templateUrl: './reportes-financieros.component.html',
  styleUrl: './reportes-financieros.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReportesFinancierosComponent {
  private readonly api = inject(ReportesService);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly descargar = LucideDownload;
  readonly consulta = consultaReactiva(
    () => this.periodo().id,
    (periodo) =>
      forkJoin({
        estado: this.api.reportesEstadoResultados({ periodo }),
        comparativo: todasLasPaginas((page) =>
          this.api.reportesComparativoMensual({ periodo, page, pageSize: 100 }),
        ),
        margen: todasLasPaginas((page) =>
          this.api.reportesMargenMensual({ periodo, page, pageSize: 100 }),
        ),
        metodos: todasLasPaginas((page) =>
          this.api.reportesVentasPorMetodo({ periodo, page, pageSize: 100 }),
        ),
      }),
  );
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const r = this.consulta.datos()?.estado;
    return r
      ? [
          {
            nombre: 'Ventas netas',
            valor: moneda(r.ventasNetas),
            icono: LucideShoppingBag,
            detalle: 'Después de devoluciones',
          },
          {
            nombre: 'Ganancia bruta',
            valor: moneda(r.gananciaBruta),
            icono: LucideWallet,
            detalle: 'Sin el costo de ventas',
          },
          {
            nombre: 'Ganancia neta',
            valor: moneda(r.gananciaNeta),
            icono: LucideTrendingUp,
            tono: r.gananciaNeta < 0 ? 'peligro' : 'ok',
            detalle: 'Incluye otros ingresos y gastos',
          },
          {
            nombre: 'Margen neto',
            valor: porcentaje(r.margenPorcentaje),
            icono: LucidePercent,
            detalle: 'Sobre las ventas netas',
          },
        ]
      : [];
  });
  readonly resultados = computed(() => {
    const r = this.consulta.datos()?.estado;
    return r
      ? [
          { nombre: 'Ventas', valor: moneda(r.ventas) },
          { nombre: 'Devoluciones', valor: moneda(-r.devoluciones || 0) },
          { nombre: 'Ventas netas', valor: moneda(r.ventasNetas), total: true },
          { nombre: 'Costo de ventas', valor: moneda(-r.costoVentas || 0) },
          { nombre: 'Ganancia bruta', valor: moneda(r.gananciaBruta), total: true },
          { nombre: 'Otros ingresos', valor: moneda(r.otrosIngresos) },
          { nombre: 'Gastos operativos', valor: moneda(-r.gastos || 0) },
          {
            nombre: 'Ganancia neta',
            valor: moneda(r.gananciaNeta),
            total: true,
            perdida: r.gananciaNeta < 0,
          },
        ]
      : [];
  });
  readonly igv = computed(() => moneda(this.consulta.datos()?.estado.igvFacturado ?? 0));
  readonly gastos = computed(
    () =>
      this.consulta
        .datos()
        ?.estado.gastosPorCategoria.map((g) => ({ titulo: g.nombre, valor: moneda(g.monto) })) ?? [],
  );
  readonly comparativo = computed<ConfiguracionGrafico>(() => {
    const datos = this.consulta.datos()?.comparativo ?? [];
    return {
      tipo: 'combinado',
      etiquetas: datos.map((m) => etiquetaPeriodo(m.mes)),
      series: [
        { tipo: 'barras', nombre: 'Ingresos', valores: datos.map((m) => m.ingresos) },
        { tipo: 'barras', nombre: 'Egresos', color: '#C2412D', valores: datos.map((m) => m.egresos) },
        {
          tipo: 'linea',
          nombre: 'Ganancia neta',
          color: '#554294',
          valores: datos.map((m) => m.gananciaNeta),
        },
      ],
    };
  });
  readonly margen = computed<ConfiguracionGrafico>(() => {
    const datos = this.consulta.datos()?.margen ?? [];
    return {
      tipo: 'linea',
      unidad: 'porcentaje',
      etiquetas: datos.map((m) => etiquetaPeriodo(m.mes)),
      series: [
        { nombre: 'Bruto', valores: datos.map((m) => m.margenBrutoPorcentaje) },
        { nombre: 'Neto', valores: datos.map((m) => m.margenNetoPorcentaje) },
      ],
    };
  });
  readonly metodos = computed<ConfiguracionGrafico>(() => {
    const datos = this.consulta.datos()?.metodos.filter((m) => m.ventas > 0) ?? [];
    return {
      tipo: 'dona',
      etiquetas: datos.map((m) => m.metodo),
      series: [{ nombre: 'Ventas', valores: datos.map((m) => m.ventas) }],
    };
  });
  readonly desglose = computed(
    () =>
      this.consulta.datos()?.metodos.map((m) => ({
        nombre: m.metodo,
        cantidad: m.cantidad,
        ventas: moneda(m.ventas),
        cobros: moneda(m.cobros),
        cuota: porcentaje(m.participacionPorcentaje),
      })) ?? [],
  );
  exportar(tipo: Reporte) {
    const periodo = this.periodo().id;
    const informes: Record<Reporte, Informe> = {
      completo: {
        titulo: 'Reporte financiero',
        descargar: (formato) => this.informes.exportacionesFinanciero({ periodo, formato }, 'response'),
      },
      estado: {
        titulo: 'Estado de resultados',
        descargar: (formato) =>
          this.informes.exportacionesReportesEstadoResultados({ periodo, formato }, 'response'),
      },
      comparativo: {
        titulo: 'Comparativo mensual',
        descargar: (formato) =>
          this.informes.exportacionesReportesComparativoMensual({ periodo, formato }, 'response'),
      },
      margen: {
        titulo: 'Margen mensual',
        descargar: (formato) =>
          this.informes.exportacionesReportesMargenMensual({ periodo, formato }, 'response'),
      },
      metodos: {
        titulo: 'Ventas por método de pago',
        descargar: (formato) =>
          this.informes.exportacionesReportesVentasPorMetodo({ periodo, formato }, 'response'),
      },
    };
    void this.exportacion.abrir(informes[tipo]);
  }
}
