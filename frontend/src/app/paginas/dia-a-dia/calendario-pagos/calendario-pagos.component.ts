import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { CalendarioMensualComponent } from '@app/compartido/componentes/calendario-mensual/calendario-mensual.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ChangeDetectionStrategy, Component, computed, inject, viewChild } from '@angular/core';
import {
  LucideDownload,
  LucideArrowDownLeft,
  LucideArrowUpRight,
  LucideWallet,
  LucideCalendar,
} from '@lucide/angular';
import { Frecuencia } from '@app/nucleo/api/model/frecuencia';
import { RecordatorioDto } from '@app/nucleo/api/model/recordatorioDto';
import { PersonalService } from '@app/nucleo/api/api/personal.service';
import { RecordatoriosService } from '@app/nucleo/api/api/recordatorios.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { diaLima, EventoCalendario } from '@app/compartido/modelos/calendario';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { filtroEstado, consultaPorEstado } from '@app/nucleo/utilidades/inventario';
import {
  valorEnum,
  estadoEditable,
  campoEstado,
  campoNumero,
  campoFecha,
} from '@app/nucleo/utilidades/abastecimiento';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import {
  mesPersonal,
  fechaDatos,
  fechaLocal,
  frecuencia,
  limites,
  nombreFrecuencia,
} from '@app/nucleo/utilidades/personal';
import { DetalleDiaComponent } from '../detalle-dia/detalle-dia.component';

@Component({
  selector: 'g-calendario-pagos',
  imports: [
    PaginaMantenimientoComponent,
    BotonComponent,
    IndicadoresComponent,
    TarjetaComponent,
    CalendarioMensualComponent,
    EstadoConsultaComponent,
  ],
  templateUrl: './calendario-pagos.component.html',
  styleUrl: './calendario-pagos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CalendarioPagosComponent {
  private readonly api = inject(PersonalService);
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  readonly descargar = LucideDownload;
  exportar() {
    const datos = { ...this.mes() };
    void this.exportacion.abrir({
      titulo: 'Calendario de pagos',
      descargar: (formato) =>
        this.informes.exportacionesPersonalCalendario({ ...datos, formato }, 'response'),
    });
  }
  readonly mes = mesPersonal();
  readonly consulta = consultaReactiva(this.mes, (m) => this.api.personalCalendario(m));
  private readonly registros = inject(RecordatoriosService);
  private readonly panel = inject(ServicioPanelLateral);
  private readonly pagina = viewChild.required(PaginaMantenimientoComponent<RecordatorioDto>);
  readonly eventos = computed<EventoCalendario[]>(
    () =>
      this.consulta.datos()?.dias.flatMap((d) =>
        d.eventos.map((e): EventoCalendario => ({
          id: e.tipo + e.id + d.dia,
          fecha: d.dia,
          titulo: e.titulo,
          tipo: e.tipo === 'Ingreso' ? 'ingreso' : e.tipo === 'Gasto' ? 'pago' : 'recordatorio',
        })),
      ) ?? [],
  );
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const d = this.consulta.datos();
    return d
      ? [
          { nombre: 'Ingresos', valor: moneda(d.ingresos), icono: LucideArrowDownLeft, tono: 'ok' },
          { nombre: 'Gastos', valor: moneda(d.gastos), icono: LucideArrowUpRight, tono: 'peligro' },
          { nombre: 'Balance', valor: moneda(d.balance), icono: LucideWallet },
          {
            nombre: 'Gastos previstos',
            valor: moneda(d.gastosPrevistos),
            icono: LucideCalendar,
            detalle: 'Ingresos previstos ' + moneda(d.ingresosPrevistos),
          },
        ]
      : [];
  });
  async ver(dia: string) {
    const eventos = this.consulta.datos()?.dias.find((d) => d.dia === dia)?.eventos ?? [];
    if (await this.panel.abrir(DetalleDiaComponent, { dia, eventos })) {
      const c = this.config();
      await this.pagina().abrir(undefined, true, {
        ...c,
        campos: c.campos.map((campo) => (campo.clave === 'fecha' ? { ...campo, inicial: dia } : campo)),
      });
    }
  }
  readonly config = computed<Mantenimiento<RecordatorioDto>>(() => {
    const rango = limites(this.mes()),
      hoy = diaLima(new Date());
    return {
      clave: 'recordatorios',
      titulo: 'Calendario de pagos',
      subtitulo: 'Consulta los movimientos previstos y registrados del mes.',
      singular: 'recordatorio',
      nuevo: 'Nuevo recordatorio',
      editar: 'Editar recordatorio',
      nombre: (x) => x.titulo,
      filtros: [filtroEstado],
      columnas: [
        { clave: 'titulo', titulo: 'Recordatorio', ordenable: true },
        { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
        { clave: 'frecuencia', titulo: 'Frecuencia', texto: (x) => nombreFrecuencia(x.frecuencia) },
        { clave: 'monto', titulo: 'Monto', tipo: 'moneda' },
        {
          clave: 'completado',
          titulo: 'Seguimiento',
          texto: (x) => (x.completado ? 'Completado' : 'Pendiente'),
        },
        { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
      ],
      campos: [
        { clave: 'titulo', etiqueta: 'Título', obligatorio: true, maximoCaracteres: 240 },
        { ...campoFecha(), inicial: hoy >= rango.desde && hoy <= rango.hasta ? hoy : rango.desde },
        frecuencia,
        { ...campoNumero('monto', 'Monto (S/)', null), obligatorio: false },
        { clave: 'detalle', etiqueta: 'Detalle', tipo: 'area' },
        { clave: 'completado', tipo: 'interruptor', etiqueta: 'Completado' },
        campoEstado,
      ],
      valores: (x) => ({ ...x, fecha: fechaLocal(x.fecha) }),
      listar: (q) => this.registros.recordatoriosListar({ ...consultaPorEstado(q), ...rango }),
      exportar: (q, formato) =>
        this.informes.exportacionesRecordatorios(
          { ...consultaPorEstado(q, true), ...rango, formato },
          'response',
        ),
      guardar: (v, x, context) => {
        const datosRecordatorio = {
          titulo: String(v['titulo']).trim(),
          detalle: String(v['detalle'] ?? '') || null,
          fecha: fechaDatos(v['fecha'], x?.fecha),
          monto: v['monto'] ? Number(v['monto']) : null,
          frecuencia: valorEnum(Frecuencia, v['frecuencia']),
          completado: Boolean(v['completado']),
          estado: estadoEditable(v['estado']),
          rowVersion: x?.rowVersion,
        };
        return x
          ? this.registros.recordatoriosActualizar({ id: x.id, datosRecordatorio }, 'body', false, {
              context,
            })
          : this.registros.recordatoriosCrear({ datosRecordatorio }, 'body', false, { context });
      },
      archivar: (x) => this.registros.recordatoriosArchivar({ id: x.id }),
      restaurar: (x) => this.registros.recordatoriosRestaurar({ id: x.id }),
    };
  });
}
