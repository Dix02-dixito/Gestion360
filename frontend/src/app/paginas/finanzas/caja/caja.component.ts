import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
import { ControlSegmentadoComponent } from '@app/compartido/componentes/control-segmentado/control-segmentado.component';
import { MovimientosCajaComponent } from '@app/compartido/componentes/movimientos-caja/movimientos-caja.component';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, signal, inject } from '@angular/core';
import {
  LucideCalculator,
  LucideDownload,
  LucideLandmark,
  LucideWallet,
  LucideArrowDownLeft,
  LucideArrowUpRight,
} from '@lucide/angular';
import { RouterLink } from '@angular/router';
import { CierreDto } from '@app/nucleo/api/model/cierreDto';
import { CajaService } from '@app/nucleo/api/api/caja.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { FuenteTabla } from '@app/compartido/modelos/pagina-resultado';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { ExportarTabla } from '@app/compartido/modelos/exportacion';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { fechas, fechaHora } from '@app/nucleo/utilidades/comercio';
import { etiquetaPeriodo } from '@app/nucleo/utilidades/inventario';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';

import { consultaCierres } from '@app/nucleo/utilidades/finanzas';
import { CierreCajaComponent } from '../cierre-caja/cierre-caja.component';

@Component({
  selector: 'g-caja',
  imports: [
    AlertaComponent,
    EncabezadoPaginaComponent,
    BotonComponent,
    IndicadoresComponent,
    TarjetaComponent,
    GraficoComponent,
    EstadoVacioComponent,
    ElementoListaComponent,
    ControlSegmentadoComponent,
    MovimientosCajaComponent,
    TablaDatosComponent,
    EstadoConsultaComponent,
    RouterLink,
  ],
  templateUrl: './caja.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CajaComponent {
  private readonly api = inject(CajaService);
  private readonly modal = inject(ServicioModal);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly ultimoCierre = signal('');
  readonly consulta = consultaReactiva(
    () => this.periodo().id,
    (periodo) => this.api.cajaResumen({ periodo }),
  );
  readonly iconos = { cerrar: LucideCalculator, descargar: LucideDownload, cuenta: LucideLandmark };
  readonly vista = signal('movimientos');
  readonly vistas = [
    { valor: 'movimientos', etiqueta: 'Movimientos' },
    { valor: 'cierres', etiqueta: 'Historial de cierres' },
  ];
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const r = this.consulta.datos();
    return r
      ? [
          {
            nombre: 'Saldo inicial',
            valor: moneda(r.saldoInicial),
            icono: LucideWallet,
            detalle: 'Al inicio del período',
          },
          {
            nombre: 'Ingresos',
            valor: moneda(r.ingresos),
            icono: LucideArrowDownLeft,
            tono: 'ok',
            detalle: 'Sin transferencias',
          },
          {
            nombre: 'Egresos',
            valor: moneda(r.egresos),
            icono: LucideArrowUpRight,
            tono: 'peligro',
            detalle: 'Sin transferencias',
          },
          {
            nombre: 'Saldo final',
            valor: moneda(r.saldoFinal),
            icono: LucideLandmark,
            detalle: 'Flujo neto de ' + moneda(r.flujoNeto),
          },
        ]
      : [];
  });
  readonly cuentas = computed(
    () =>
      this.consulta.datos()?.cuentas.map((c) => ({
        ...c,
        actual: moneda(c.saldoActual),
        final: 'Fin del período · ' + moneda(c.saldoFinal),
      })) ?? [],
  );
  readonly flujo = computed<ConfiguracionGrafico | null>(() => {
    const dias = this.consulta.datos()?.flujoDiario;
    if (!dias?.length) return null;
    const series = [
      { nombre: 'Ingresos', valores: dias.map((d) => d.ingresos) },
      { nombre: 'Egresos', valores: dias.map((d) => d.egresos), color: '#C2412D' },
      {
        nombre: 'Transferencias recibidas',
        valores: dias.map((d) => d.transferenciasRecibidas),
        color: '#2E6F9E',
      },
      {
        nombre: 'Transferencias enviadas',
        valores: dias.map((d) => d.transferenciasEnviadas),
        color: '#554294',
      },
      {
        nombre: 'Ajustes por anulación',
        valores: dias.map((d) => d.ajustesAnulacion),
        color: '#A86A12',
      },
    ];
    return {
      tipo: 'barras',
      apilado: true,
      etiquetas: dias.map((d) => etiquetaPeriodo(d.fecha)),
      series: series.filter((s, i) => i < 2 || s.valores.some((v) => v !== 0)),
    };
  });
  readonly filtros = computed<FiltroTabla[]>(() => [
    {
      clave: 'cuentaId',
      titulo: 'Todas las cuentas',
      opciones: this.cuentas().map((c) => ({ valor: c.cuentaId, etiqueta: c.nombre })),
    },
    ...fechas,
  ]);
  readonly columnas: ColumnaTabla<CierreDto>[] = [
    {
      clave: 'fecha',
      anchoMinimo: 162,
      titulo: 'Fecha',
      texto: (c) => fechaHora(c.fecha),
      ordenable: true,
    },
    { clave: 'cuenta', anchoMinimo: 120, titulo: 'Cuenta' },
    { clave: 'esperado', titulo: 'Esperado', tipo: 'moneda', ordenable: true },
    { clave: 'contado', titulo: 'Contado', tipo: 'moneda', ordenable: true },
    { clave: 'diferencia', titulo: 'Diferencia', tipo: 'moneda', ordenable: true },
    { clave: 'observacion', anchoMinimo: 180, titulo: 'Observación' },
  ];
  readonly cierres: FuenteTabla<CierreDto> = (q) => this.api.cajaCierres(consultaCierres(q));
  readonly exportar: ExportarTabla = (q, formato) =>
    this.informes.exportacionesCajaCierres({ ...consultaCierres(q, true), formato }, 'response');
  resumen() {
    const periodo = this.periodo().id;
    void this.exportacion.abrir({
      titulo: 'Resumen de caja',
      descargar: (formato) => this.informes.exportacionesCajaResumen({ periodo, formato }, 'response'),
    });
  }
  async cerrar() {
    const resultado = await this.modal.abrir(CierreCajaComponent, undefined);
    if (resultado) {
      this.ultimoCierre.set(
        'Cierre registrado el ' +
          fechaHora(resultado.fecha) +
          ' en ' +
          resultado.cuenta +
          ' · Diferencia de ' +
          moneda(resultado.diferencia),
      );
      this.vista.set('cierres');
      this.consulta.recargar();
    }
  }
}
