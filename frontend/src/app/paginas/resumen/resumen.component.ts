import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  LucideDynamicIcon,
  LucideBanknote,
  LucideWallet,
  LucideArrowUpRight,
  LucideShoppingBag,
  LucideTrendingUp,
  LucidePiggyBank,
  LucideArrowLeft,
} from '@lucide/angular';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { ConfiguracionGrafico, paletas } from '@app/nucleo/utilidades/graficos';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { LucideDownload } from '@lucide/angular';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { NegocioService } from '@app/nucleo/api/api/negocio.service';
import { PersonalService } from '@app/nucleo/api/api/personal.service';
import { DashboardDto } from '@app/nucleo/api/model/dashboardDto';
import { DashboardPersonalDto } from '@app/nucleo/api/model/dashboardPersonalDto';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { TarjetaKpiComponent } from '@app/compartido/componentes/tarjeta-kpi/tarjeta-kpi.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { EsqueletoCargaComponent } from '@app/compartido/componentes/esqueleto-carga/esqueleto-carga.component';
import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
function indicador(
  nombre: string,
  valor: number,
  icono: IndicadorVista['icono'],
  tono: IndicadorVista['tono'],
  variacion?: number | null,
): IndicadorVista {
  return { nombre, valor: moneda(valor), icono, tono, variacion, inverso: tono === 'peligro' };
}
function negocio(d: DashboardDto) {
  const k = d.kpis;
  const semanal = d.ventasMensuales.length === 1;
  const serie = semanal ? d.ventasSemanales : d.ventasMensuales;
  return {
    indicadores: [
      indicador(
        'Ventas totales',
        k.ventasTotales.valor,
        LucideShoppingBag,
        'acento',
        k.ventasTotales.variacionPorcentaje,
      ),
      indicador(
        'Dinero cobrado',
        k.dineroCobrado.valor,
        LucideBanknote,
        'ok',
        k.dineroCobrado.variacionPorcentaje,
      ),
      indicador('Gastos', k.gastos.valor, LucideArrowUpRight, 'peligro', k.gastos.variacionPorcentaje),
      indicador(
        'Ganancias',
        k.ganancias.valor,
        LucideTrendingUp,
        'acento',
        k.ganancias.variacionPorcentaje,
      ),
    ],
    titulo: 'Evolución de ventas',
    descripcion: semanal ? 'Total vendido por semana' : 'Total vendido por mes',
    grafico: {
      tipo: 'linea',
      etiquetas: serie.map((s) => etiqueta(s.periodo)),
      series: [{ nombre: 'Ventas', valores: serie.map((s) => s.monto) }],
    } satisfies ConfiguracionGrafico,
    grupo: 'Ventas por categoría',
    categorias: categorias(d.categoriasConMasIngresos, paletas.negocio),
  };
}
function personal(d: DashboardPersonalDto) {
  const serie = d.comparativoSeisMeses;
  return {
    indicadores: [
      indicador('Ingresos', d.ingresos, LucideBanknote, 'ok'),
      indicador('Gastos', d.gastos, LucideArrowUpRight, 'peligro'),
      indicador('Puedo ahorrar', d.balance, LucidePiggyBank, 'acento'),
      indicador('Saldo de cuentas', d.saldoCuentasPersonales, LucideWallet, 'acento'),
    ],
    titulo: 'Ingresos y gastos',
    descripcion: 'Comparación de los últimos 6 meses',
    grafico: {
      tipo: 'linea',
      etiquetas: serie.map((s) => etiqueta(s.mes)),
      series: [
        { nombre: 'Ingresos', valores: serie.map((s) => s.ingresos) },
        { nombre: 'Gastos', valores: serie.map((s) => s.gastos) },
      ],
    } satisfies ConfiguracionGrafico,
    grupo: 'Gastos por categoría',
    categorias: categorias(d.distribucionPorCategoria, paletas.personal),
  };
}
function etiqueta(fecha: string) {
  const mensual = fecha.length === 7;
  return new Date(fecha + (mensual ? '-01' : '') + 'T12:00:00Z').toLocaleDateString('es-PE', {
    timeZone: 'America/Lima',
    month: 'short',
    day: mensual ? undefined : 'numeric',
  });
}
function categorias(grupos: { nombre: string; monto: number }[], paleta: string[]) {
  const total = grupos.reduce((s, g) => s + g.monto, 0);
  return grupos.slice(0, 5).map((g, i) => ({
    nombre: g.nombre,
    monto: moneda(g.monto),
    porcentaje: total ? (g.monto / total) * 100 : 0,
    color: paleta[i],
  }));
}
@Component({
  selector: 'g-resumen',
  templateUrl: './resumen.component.html',
  styleUrl: './resumen.component.scss',
  imports: [
    LucideDynamicIcon,
    RouterLink,
    GraficoComponent,
    TarjetaComponent,
    TarjetaKpiComponent,
    EncabezadoPaginaComponent,
    EsqueletoCargaComponent,
    BarraProgresoComponent,
    BotonComponent,
    EstadoVacioComponent,
    AlertaComponent,
  ],

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResumenComponent {
  private readonly ruta = inject(ActivatedRoute);
  private readonly negocio = inject(NegocioService);
  private readonly personal = inject(PersonalService);
  readonly espacio = inject(EstadoEspacio);
  readonly periodo = inject(EstadoPeriodo);
  readonly intento = signal(0);
  readonly volver = LucideArrowLeft;
  readonly titulo: string = this.ruta.snapshot.data['titulo'] ?? 'Resultado de búsqueda';
  private readonly informes = inject(ServicioExportacion);
  private readonly exportaciones = inject(ExportacionesService);
  readonly descarga = LucideDownload;
  exportar() {
    const { espacio, periodo } = this.consulta();
    void this.informes.abrir({
      titulo: 'Resumen de ' + this.espacio.titulo(),
      descargar: (formato) =>
        espacio === 'negocio'
          ? this.exportaciones.exportacionesNegocioDashboard({ periodo, formato }, 'response')
          : this.exportaciones.exportacionesPersonalDashboard({ periodo, formato }, 'response'),
    });
  }
  readonly panel = this.titulo === 'Dashboard';
  readonly reintentar = () => this.intento.update((i) => i + 1);
  private readonly seccion = this.ruta.snapshot.url[0]?.path;
  private readonly consulta = computed(() => ({
    periodo: this.periodo.seleccionado().id,
    espacio:
      this.seccion === 'personal' || this.seccion === 'negocio' ? this.seccion : this.espacio.actual(),
    intento: this.intento(),
  }));
  readonly datos = toSignal(
    toObservable(this.consulta).pipe(
      switchMap((c) => {
        const solicitud =
          c.espacio === 'negocio'
            ? this.negocio.negocioDashboard({ periodo: c.periodo }).pipe(map(negocio))
            : this.personal.personalDashboard({ periodo: c.periodo }).pipe(map(personal));
        return solicitud.pipe(
          startWith(null),
          catchError(() => of('error' as const)),
        );
      }),
    ),
  );
}
