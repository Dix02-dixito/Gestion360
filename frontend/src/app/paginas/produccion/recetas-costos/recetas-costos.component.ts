import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  LucideArchive,
  LucideArchiveRestore,
  LucideCalculator,
  LucideClipboardList,
  LucideDownload,
  LucideDynamicIcon,
  LucideFactory,
  LucideLayers,
  LucidePackage,
  LucidePencil,
  LucidePlus,
  LucideTrendingUp,
} from '@lucide/angular';
import { forkJoin, map, of } from 'rxjs';
import { EditorRecetaComponent } from '../editor-receta/editor-receta.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BarraFiltrosComponent } from '@app/compartido/componentes/barra-filtros/barra-filtros.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { PaginacionComponent } from '@app/compartido/componentes/paginacion/paginacion.component';
import { TablaInsumosComponent } from '@app/compartido/componentes/tabla-insumos/tabla-insumos.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { RecetaDto } from '@app/nucleo/api/model/recetaDto';
import { RecetaResumenDto } from '@app/nucleo/api/model/recetaResumenDto';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { EstadoTablas, SeleccionTabla, inicialTabla } from '@app/nucleo/estado/estado-tablas';
import { ServicioAbastecimiento } from '@app/nucleo/servicios/servicio-abastecimiento';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioPanelLateral } from '@app/nucleo/servicios/servicio-panel-lateral';
import { consultaRecetas } from '@app/nucleo/utilidades/abastecimiento';
import { Accion } from '@app/nucleo/utilidades/accion';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';
import { filtroEstado } from '@app/nucleo/utilidades/inventario';
import { SimuladorPrecioComponent } from '@app/paginas/produccion/simulador-precio/simulador-precio.component';

@Component({
  selector: 'g-recetas-costos',
  imports: [
    EncabezadoPaginaComponent,
    BotonComponent,
    AlertaComponent,
    BarraFiltrosComponent,
    IndicadoresComponent,
    TarjetaComponent,
    PaginacionComponent,
    InsigniaEstadoComponent,
    BotonIconoComponent,
    TablaInsumosComponent,
    GraficoComponent,
    ListaDetalleComponent,
    SimuladorPrecioComponent,
    EstadoConsultaComponent,
    EstadoVacioComponent,
    RouterLink,
    LucideDynamicIcon,
  ],
  templateUrl: './recetas-costos.component.html',
  styleUrl: './recetas-costos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RecetasCostosComponent {
  private readonly servicio = inject(ServicioAbastecimiento);
  private readonly api = this.servicio.recetas;
  private readonly informes = inject(ExportacionesService);
  private readonly exportacion = inject(ServicioExportacion);
  private readonly panel = inject(ServicioPanelLateral);
  private readonly modal = inject(ServicioModal);
  private readonly memoria = inject(EstadoTablas);
  private readonly llave = inject(ServicioAutenticacion).id() + '/negocio/recetas';
  private readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly accion = new Accion();
  readonly seleccion = signal<SeleccionTabla>(this.memoria.obtener(this.llave) ?? inicialTabla(6, []));
  readonly elegido = signal('');
  readonly iconos = {
    alta: LucidePlus,
    editar: LucidePencil,
    descargar: LucideDownload,
    archivar: LucideArchive,
    restaurar: LucideArchiveRestore,
    producir: LucideFactory,
    receta: LucideClipboardList,
  };
  readonly productos = consultaReactiva(
    () => null,
    () => this.servicio.inventario.productos(),
  );
  readonly filtros = computed<FiltroTabla[]>(() => [
    filtroEstado,
    {
      clave: 'productoId',
      titulo: 'Todos los productos',
      opciones: this.productos.datos()?.map((p) => ({ valor: p.id, etiqueta: p.nombre })),
    },
  ]);
  readonly filtrado = computed(
    () => !!this.seleccion().search || Object.values(this.seleccion().filtros).some(Boolean),
  );
  private readonly consulta = computed(() => ({ ...this.seleccion(), periodo: this.periodo().id }));
  readonly lista = consultaReactiva(this.consulta, (q) => this.api.recetasListar(consultaRecetas(q)));
  readonly actual = computed(() => {
    const items = this.lista.datos()?.items;
    return items?.find((x) => x.id === this.elegido()) ?? items?.[0];
  });
  readonly ficha = consultaReactiva(this.actual, (r) => {
    if (!r || r.estado === 'Archivado') return of(null);
    const id = r.id;
    return forkJoin({
      receta: this.api.recetasObtener({ id }),
      costeo: this.api.recetasCosteo({ id }),
    }).pipe(
      map(({ receta, costeo: c }) => {
        const grafico: ConfiguracionGrafico = {
          tipo: 'dona',
          etiquetas: ['Materiales', 'Mano de obra', 'Costos indirectos'],
          series: [{ nombre: 'Costo', valores: [c.costoMateriales, c.manoObra, c.costosIndirectos] }],
        };
        const indicadores: IndicadorVista[] = [
          { nombre: 'Materiales', valor: moneda(c.costoMateriales), icono: LucidePackage },
          {
            nombre: 'Costo del lote',
            valor: moneda(c.totalLote),
            icono: LucideLayers,
            detalle: receta.rendimiento + ' unidades',
          },
          { nombre: 'Costo unitario', valor: moneda(c.costoUnitario), icono: LucideCalculator },
          {
            nombre: 'Margen actual',
            valor: porcentaje(c.margen),
            icono: LucideTrendingUp,
            tono: c.margen < 0 ? 'peligro' : 'ok',
            detalle: 'Precio ' + moneda(c.precio),
          },
        ];
        const desglose = [
          { etiqueta: 'Materiales', valor: moneda(c.costoMateriales) },
          { etiqueta: 'Mano de obra', valor: moneda(c.manoObra) },
          { etiqueta: 'Costos indirectos', valor: moneda(c.costosIndirectos) },
        ];
        return { receta, c, grafico, indicadores, desglose };
      }),
    );
  });
  cambiar(cambios: Partial<SeleccionTabla>) {
    const q = { ...this.seleccion(), page: 1, ...cambios };
    this.elegido.set('');
    this.seleccion.set(q);
    this.memoria.guardar(this.llave, q);
  }
  filtrar(f: { clave: string; valor: string }) {
    this.cambiar({ filtros: { ...this.seleccion().filtros, [f.clave]: f.valor } });
  }
  limpiar() {
    this.cambiar({ search: undefined, filtros: {} });
  }
  async editar(r: RecetaDto | null) {
    const guardada = await this.panel.abrir(EditorRecetaComponent, r);
    if (guardada) {
      this.cambiar({ search: guardada.nombre, filtros: { estado: guardada.estado } });
      this.elegido.set(guardada.id);
    }
  }
  async archivo(r: RecetaResumenDto) {
    const restaurar = r.estado === 'Archivado',
      verbo = restaurar ? 'Restaurar' : 'Archivar';
    if (
      !(await this.modal.confirmar({
        titulo: verbo + ' receta',
        texto: '¿Quieres ' + verbo.toLowerCase() + ' «' + r.nombre + '»?',
        confirmar: verbo,
        peligro: !restaurar,
      }))
    )
      return;
    const id = r.id;
    this.accion.ejecutar(
      restaurar ? this.api.recetasRestaurar({ id }) : this.api.recetasArchivar({ id }),
      () => this.cambiar({ page: 1 }),
      restaurar ? 'Receta restaurada.' : 'Receta archivada.',
    );
  }
  exportar(id?: string) {
    const q = consultaRecetas(this.consulta(), true);
    void this.exportacion.abrir({
      titulo: id ? 'Costeo de receta' : 'Recetas',
      descargar: (formato) =>
        id
          ? this.informes.exportacionesRecetasCosteo({ id, formato }, 'response')
          : this.informes.exportacionesRecetas({ ...q, formato }, 'response'),
    });
  }
}
