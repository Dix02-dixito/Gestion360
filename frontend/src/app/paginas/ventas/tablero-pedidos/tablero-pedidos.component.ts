import { Component, ChangeDetectionStrategy, inject, signal, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  CdkDrag,
  CdkDragDrop,
  CdkDragHandle,
  CdkDropList,
  CdkDropListGroup,
} from '@angular/cdk/drag-drop';
import {
  LucideDynamicIcon,
  LucideGripVertical,
  LucideArrowRight,
  LucideDownload,
  LucideCalendarDays,
} from '@lucide/angular';
import { forkJoin, map, of, switchMap } from 'rxjs';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { EstadoPedido } from '@app/nucleo/api/model/estadoPedido';
import { PedidoResumenDto } from '@app/nucleo/api/model/pedidoResumenDto';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { EstadoTablas, inicialTabla, SeleccionTabla } from '@app/nucleo/estado/estado-tablas';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import { ServicioPedidos } from '@app/nucleo/servicios/servicio-pedidos';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import {
  consultaPedidos,
  siguiente,
  nombreEstado,
  etiquetaCanal,
} from '@app/nucleo/utilidades/comercio';
import { fechaCorta, moneda } from '@app/nucleo/utilidades/formatos';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { BarraFiltrosComponent } from '@app/compartido/componentes/barra-filtros/barra-filtros.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { PaginacionComponent } from '@app/compartido/componentes/paginacion/paginacion.component';
@Component({
  selector: 'g-tablero-pedidos',
  imports: [
    RouterLink,
    CdkDropListGroup,
    CdkDropList,
    CdkDrag,
    CdkDragHandle,
    LucideDynamicIcon,
    BarraFiltrosComponent,
    EstadoConsultaComponent,
    EstadoVacioComponent,
    InsigniaEstadoComponent,
    BotonComponent,
    BotonIconoComponent,
    PaginacionComponent,
  ],
  templateUrl: './tablero-pedidos.component.html',
  styleUrl: './tablero-pedidos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TableroPedidosComponent {
  readonly filtros = input.required<readonly FiltroTabla[]>();
  private readonly memoria = inject(EstadoTablas);
  private readonly llave = inject(ServicioAutenticacion).id() + '/negocio/tablero';
  private readonly periodo = inject(EstadoPeriodo).seleccionado;
  private readonly exportacion = inject(ServicioExportacion);
  private readonly informes = inject(ExportacionesService);
  readonly servicio = inject(ServicioPedidos);
  readonly seleccion = signal<SeleccionTabla>(this.memoria.obtener(this.llave) ?? inicialTabla(6, []));
  readonly activo = computed(
    () => !!this.seleccion().search || Object.values(this.seleccion().filtros).some(Boolean),
  );
  private readonly paginas = signal<Partial<Record<EstadoPedido, number>>>({});
  readonly iconos = {
    avanzar: LucideArrowRight,
    mover: LucideGripVertical,
    descargar: LucideDownload,
    fecha: LucideCalendarDays,
  };
  readonly dinero = moneda;
  readonly fecha = fechaCorta;
  readonly canal = etiquetaCanal;
  readonly proximo = siguiente;
  readonly estados = nombreEstado;
  private readonly parametros = computed(() => ({ ...this.seleccion(), periodo: this.periodo().id }));
  readonly consulta = consultaReactiva(
    () => ({ parametros: this.parametros(), paginas: this.paginas() }),
    ({ parametros, paginas }) => {
      const q = consultaPedidos(parametros);
      return this.servicio.api.pedidosKanban(q).pipe(
        switchMap((lista) =>
          forkJoin(
            lista
              .filter((c) => c.estado !== 'Cancelado')
              .map((c) => {
                const page = Math.min(paginas[c.estado] ?? 1, c.pedidos.totalPages);
                return page > 1
                  ? this.servicio.api
                      .pedidosListar({ ...q, estado: c.estado, page })
                      .pipe(map((pedidos) => ({ ...c, pedidos })))
                  : of(c);
              }),
          ),
        ),
        map((columnas) => ({ columnas, total: columnas.reduce((s, c) => s + c.conteo, 0) })),
      );
    },
  );
  cambiar(cambios: Partial<SeleccionTabla>) {
    const seleccion = { ...this.seleccion(), ...cambios };
    this.seleccion.set(seleccion);
    this.memoria.guardar(this.llave, seleccion);
    this.paginas.set({});
  }
  filtrar({ clave, valor }: { clave: string; valor: string }) {
    const filtros = { ...this.seleccion().filtros };
    if (valor) filtros[clave] = valor;
    else delete filtros[clave];
    this.cambiar({ filtros });
  }
  limpiar() {
    this.cambiar({ filtros: {}, search: undefined });
  }
  paginar(estado: EstadoPedido, page: number) {
    this.paginas.update((p) => ({ ...p, [estado]: page }));
  }
  permite = (arrastre: CdkDrag<PedidoResumenDto>, destino: CdkDropList<EstadoPedido>) =>
    siguiente[arrastre.data.estado] === destino.data;
  soltar(evento: CdkDragDrop<EstadoPedido, EstadoPedido, PedidoResumenDto>) {
    if (evento.isPointerOverContainer && siguiente[evento.item.data.estado] === evento.container.data)
      void this.avanzar(evento.item.data);
  }
  async avanzar(p: PedidoResumenDto) {
    if ((await this.servicio.avanzar(p)) || this.servicio.error()) this.consulta.recargar();
  }
  exportar() {
    const q = consultaPedidos(this.parametros(), true);
    void this.exportacion.abrir({
      titulo: 'Tablero de pedidos',
      descargar: (formato) => this.informes.exportacionesPedidosKanban({ ...q, formato }, 'response'),
    });
  }
}
