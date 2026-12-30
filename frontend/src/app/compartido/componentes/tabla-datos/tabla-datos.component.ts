import {
  Component,
  ChangeDetectionStrategy,
  input,
  output,
  computed,
  inject,
  signal,
  linkedSignal,
  untracked,
  TemplateRef,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { toObservable, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { defer, catchError, map, of, switchMap } from 'rxjs';
import {
  LucideDynamicIcon,
  LucideArrowUpDown,
  LucideArrowDown,
  LucideArrowUp,
  LucideDownload,
} from '@lucide/angular';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { EstadoTablas, inicialTabla, SeleccionTabla } from '@app/nucleo/estado/estado-tablas';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { ConsultaTabla, FuenteTabla, PaginaResultado } from '../../modelos/pagina-resultado';
import { ExportarTabla } from '../../modelos/exportacion';
import { ColumnaTabla } from '../../modelos/columna-tabla';
import { FiltroTabla } from '../../modelos/filtro-tabla';
import { BarraFiltrosComponent } from '../barra-filtros/barra-filtros.component';
import { PaginacionComponent } from '../paginacion/paginacion.component';
import { InsigniaEstadoComponent } from '../insignia-estado/insignia-estado.component';
import { BotonComponent } from '../boton/boton.component';
import { EstadoVacioComponent } from '../estado-vacio/estado-vacio.component';
import { EsqueletoCargaComponent } from '../esqueleto-carga/esqueleto-carga.component';
import { valorCelda } from '../../modelos/valor-celda';
@Component({
  selector: 'g-tabla-datos',
  templateUrl: './tabla-datos.component.html',
  styleUrl: './tabla-datos.component.scss',
  imports: [
    NgTemplateOutlet,
    LucideDynamicIcon,
    BarraFiltrosComponent,
    PaginacionComponent,
    InsigniaEstadoComponent,
    BotonComponent,
    EstadoVacioComponent,
    EsqueletoCargaComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TablaDatosComponent<T extends object> {
  readonly clave = input.required<string>();
  readonly titulo = input.required<string>();
  readonly columnas = input.required<readonly ColumnaTabla<T>[]>();
  readonly fuente = input.required<FuenteTabla<T>>();
  readonly filtros = input<readonly FiltroTabla[]>([]);
  readonly acciones = input<TemplateRef<{ $implicit: T }>>();
  readonly exportar = input<ExportarTabla>();
  readonly tamano = input(10);
  readonly buscar = input('Buscar…');
  readonly clicable = input(true);
  readonly identificar = input<(fila: T) => string>((fila) => {
    if ('id' in fila) return String(fila.id);
    if ('documentoId' in fila) return String(fila.documentoId);
    throw new Error('Define identificar para la tabla sin id.');
  });
  readonly seleccionar = output<T>();
  readonly recibida = output<PaginaResultado<T>>();
  private readonly memoria = inject(EstadoTablas);
  private readonly espacio = inject(EstadoEspacio);
  private readonly periodo = inject(EstadoPeriodo);
  private readonly sesion = inject(ServicioAutenticacion);
  private readonly informes = inject(ServicioExportacion);
  readonly iconos = {
    az: LucideArrowUp,
    za: LucideArrowDown,
    ordenar: LucideArrowUpDown,
    exportar: LucideDownload,
  };
  private readonly llave = computed(() =>
    [this.sesion.id(), this.espacio.actual(), this.clave()].join('/'),
  );
  readonly seleccion = linkedSignal<SeleccionTabla>(
    () => this.memoria.obtener(this.llave()) ?? inicialTabla(this.tamano(), untracked(this.filtros)),
  );
  readonly consulta = computed<ConsultaTabla>(() => ({
    ...this.seleccion(),
    periodo: this.periodo.seleccionado().id,
  }));
  readonly filtrado = computed(
    () => !!this.seleccion().search || Object.values(this.seleccion().filtros).some(Boolean),
  );
  readonly estado = signal<'cargando' | 'datos' | 'error'>('cargando');
  readonly pagina = signal<PaginaResultado<T> | null>(null);
  private readonly version = signal(0);
  private readonly solicitud = computed(() => ({
    consulta: this.consulta(),
    version: this.version(),
    fuente: this.fuente(),
  }));
  readonly vistaColumnas = computed(() =>
    this.columnas().map((col) => ({
      ...col,
      alinear:
        col.alineacion ?? (col.tipo === 'moneda' || col.tipo === 'porcentaje' ? 'derecha' : 'izquierda'),
      orden: typeof col.ordenable === 'string' ? col.ordenable : col.clave,
    })),
  );
  readonly filas = computed(
    () =>
      this.pagina()?.items.map((fila) => ({
        id: this.identificar()(fila),
        dato: fila,
        celdas: this.vistaColumnas().map((col) => ({
          col,
          valor: fila[col.clave],
          texto: valorCelda(fila, col),
        })),
      })) ?? [],
  );
  constructor() {
    toObservable(this.solicitud)
      .pipe(
        switchMap(({ consulta, fuente }) => {
          this.estado.set('cargando');
          return defer(() => fuente(consulta)).pipe(
            map((pagina) => ({ pagina, consulta })),
            catchError(() => of(null)),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((respuesta) => {
        if (!respuesta) {
          this.pagina.set(null);
          this.estado.set('error');
          return;
        }
        const { consulta, pagina } = respuesta;
        if (consulta.page > Math.max(1, pagina.totalPages)) {
          this.cambiar({ page: Math.max(1, pagina.totalPages) });
          return;
        }
        this.pagina.set(pagina);
        this.estado.set('datos');
        this.recibida.emit(pagina);
      });
  }
  recargar() {
    this.version.update((n) => n + 1);
  }
  cambiar(cambio: Partial<SeleccionTabla>) {
    const seleccion = { ...this.seleccion(), page: 1, ...cambio };
    this.seleccion.set(seleccion);
    this.memoria.guardar(this.llave(), seleccion);
  }
  filtrar({ clave, valor }: { clave: string; valor: string }) {
    const filtros = { ...this.seleccion().filtros };
    if (valor) filtros[clave] = valor;
    else delete filtros[clave];
    this.cambiar({ filtros });
  }
  ordenar(clave: string) {
    const seleccion = this.seleccion();
    this.cambiar({
      sortBy: clave,
      sortDir: seleccion.sortBy === clave && seleccion.sortDir === 'asc' ? 'desc' : 'asc',
    });
  }
  limpiar() {
    this.cambiar({ search: undefined, filtros: {} });
  }
  abrir(evento: Event, fila: T) {
    if (
      !this.clicable() ||
      (evento.target instanceof Element &&
        evento.target.closest('button,a,input,select,[data-acciones]'))
    )
      return;
    this.seleccionar.emit(fila);
  }
  descargar() {
    const exportar = this.exportar();
    const consulta = this.consulta();
    if (exportar)
      void this.informes.abrir({
        titulo: this.titulo(),
        descargar: (formato) => exportar(consulta, formato),
      });
  }
}
