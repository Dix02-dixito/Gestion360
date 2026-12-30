import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { RangoAhorroComponent } from '@app/compartido/componentes/rango-ahorro/rango-ahorro.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, signal, inject } from '@angular/core';
import {
  LucideDownload,
  LucideWallet,
  LucidePiggyBank,
  LucideTarget,
  LucideChartPie,
  LucideCalendarDays,
  LucideShoppingBag,
  LucideCoffee,
  LucideClock,
} from '@lucide/angular';
import { RouterLink } from '@angular/router';
import { PersonalService } from '@app/nucleo/api/api/personal.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { moneda, porcentaje, fechaCorta } from '@app/nucleo/utilidades/formatos';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { comparacion, distribucion } from '@app/nucleo/utilidades/personal';
@Component({
  selector: 'g-panel-personal',
  imports: [
    EncabezadoPaginaComponent,
    BotonComponent,
    IndicadoresComponent,
    TarjetaComponent,
    GraficoComponent,
    ElementoListaComponent,
    RangoAhorroComponent,
    EstadoConsultaComponent,
    RouterLink,
  ],
  templateUrl: './panel-personal.component.html',
  styleUrl: './panel-personal.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PanelPersonalComponent {
  private readonly api = inject(PersonalService);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  readonly descargar = LucideDownload;
  exportar() {
    const datos = { periodo: this.periodo().id };
    void this.exportacion.abrir({
      titulo: 'Mi día a día',
      descargar: (formato) =>
        this.informes.exportacionesPersonalDashboard({ ...datos, formato }, 'response'),
    });
  }
  readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly consulta = consultaReactiva(
    () => this.periodo().id,
    (periodo) => this.api.personalDashboard({ periodo }),
  );
  readonly dinero = moneda;
  readonly fecha = fechaCorta;
  readonly reduccion = signal(20);
  readonly ahorro = computed(() =>
    moneda(((this.consulta.datos()?.gastosHormiga ?? 0) * this.reduccion()) / 100),
  );
  readonly mensual = computed(() => comparacion(this.consulta.datos()?.comparativoSeisMeses ?? []));
  readonly dona = computed(() => distribucion(this.consulta.datos()?.distribucionPorCategoria ?? []));
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const d = this.consulta.datos();
    return d
      ? [
          { nombre: 'Saldo personal', valor: moneda(d.saldoCuentasPersonales), icono: LucideWallet },
          {
            nombre: 'Tasa de ahorro',
            valor: d.tasaAhorro == null ? '—' : porcentaje(d.tasaAhorro),
            icono: LucidePiggyBank,
            tono: 'ok',
          },
          {
            nombre: 'Avance de la meta',
            valor: d.porcentajeAhorroMeta == null ? '—' : porcentaje(d.porcentajeAhorroMeta),
            detalle: d.meta?.nombre ?? 'Sin meta activa',
            icono: LucideTarget,
          },
          {
            nombre: 'Presupuesto disponible',
            valor: moneda(d.presupuestoDisponible),
            detalle: 'De ' + moneda(d.presupuesto),
            icono: LucideChartPie,
          },
          { nombre: 'Gastos fijos', valor: moneda(d.gastosFijos), icono: LucideCalendarDays },
          { nombre: 'Gastos variables', valor: moneda(d.gastosVariables), icono: LucideShoppingBag },
          {
            nombre: 'Gastos hormiga',
            valor: moneda(d.gastosHormiga),
            icono: LucideCoffee,
            tono: 'aviso',
          },
          { nombre: 'Próximos pagos', valor: String(d.proximosPagos.length), icono: LucideClock },
        ]
      : [];
  });
}
