import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { LucideDownload, LucidePiggyBank, LucideAward, LucideWallet } from '@lucide/angular';
import { PersonalService } from '@app/nucleo/api/api/personal.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { etiquetaPeriodo } from '@app/nucleo/utilidades/inventario';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';

@Component({
  selector: 'g-reportes-personales',
  imports: [
    EncabezadoPaginaComponent,
    BotonComponent,
    IndicadoresComponent,
    TarjetaComponent,
    GraficoComponent,
    EstadoVacioComponent,
    EstadoConsultaComponent,
  ],
  templateUrl: './reportes-personales.component.html',
  styleUrl: './reportes-personales.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReportesPersonalesComponent {
  private readonly api = inject(PersonalService);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  readonly descargar = LucideDownload;
  exportar() {
    const datos = { periodo: this.periodo().id };
    void this.exportacion.abrir({
      titulo: 'Reportes personales',
      descargar: (formato) =>
        this.informes.exportacionesPersonalReportes({ ...datos, formato }, 'response'),
    });
  }
  readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly consulta = consultaReactiva(
    () => this.periodo().id,
    (periodo) => this.api.personalReportes({ periodo }),
  );
  readonly dinero = moneda;
  readonly mes = etiquetaPeriodo;
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const d = this.consulta.datos();
    return d
      ? [
          {
            nombre: 'Ahorro acumulado',
            valor: moneda(d.ahorroAcumulado),
            icono: LucidePiggyBank,
            tono: 'ok',
          },
          {
            nombre: 'Mejor mes',
            valor: d.mejorMes ? etiquetaPeriodo(d.mejorMes.mes) : '—',
            detalle: d.mejorMes ? moneda(d.mejorMes.ahorro) : '',
            icono: LucideAward,
          },
          { nombre: 'Gasto promedio', valor: moneda(d.gastoPromedio), icono: LucideWallet },
        ]
      : [];
  });
  readonly meses = computed(() => this.consulta.datos()?.mensual ?? []);
  readonly acumulado = computed<ConfiguracionGrafico>(() => ({
    tipo: 'linea',
    etiquetas: this.meses().map((m) => etiquetaPeriodo(m.mes)),
    series: [
      { nombre: 'Ahorro acumulado', valores: this.meses().map((m) => m.ahorroAcumulado), relleno: true },
    ],
  }));
  readonly tasa = computed<ConfiguracionGrafico>(() => {
    const meses = this.meses().filter((m) => m.tasaAhorro != null);
    return {
      tipo: 'barras',
      unidad: 'porcentaje',
      etiquetas: meses.map((m) => etiquetaPeriodo(m.mes)),
      series: [{ nombre: 'Tasa de ahorro', valores: meses.map((m) => m.tasaAhorro ?? 0) }],
    };
  });
  readonly filas = computed(
    () =>
      this.consulta.datos()?.comparativoPorCategoria.map((c) => ({
        ...c,
        importes: this.meses().map((m) => ({
          mes: m.mes,
          monto: c.meses.find((x) => x.periodo === m.mes)?.monto ?? 0,
        })),
      })) ?? [],
  );
}
