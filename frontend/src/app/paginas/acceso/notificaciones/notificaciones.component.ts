import { Component, ChangeDetectionStrategy, computed, signal, inject, DestroyRef } from '@angular/core';
import { Router } from '@angular/router';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { switchMap, of, startWith, map, catchError, Observable, tap } from 'rxjs';
import {
  LucideDynamicIcon,
  LucideIcon,
  LucideCheck,
  LucideCheckCheck,
  LucideTrash2,
  LucidePackage,
  LucideTriangleAlert,
  LucideBanknote,
  LucideBell,
  LucideTruck,
  LucideCalendarClock,
  LucideWallet,
  LucideChartPie,
  LucideDownload,
} from '@lucide/angular';
import { NotificacionesService } from '@app/nucleo/api/api/notificaciones.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { TipoNotificacion } from '@app/nucleo/api/model/tipoNotificacion';
import { NotificacionDto } from '@app/nucleo/api/model/notificacionDto';
import { AvisosDto } from '@app/nucleo/api/model/avisosDto';
import { Espacio } from '@app/nucleo/api/model/espacio';
import { EstadoNotificaciones } from '@app/nucleo/estado/estado-notificaciones';
import { EstadoPerfil } from '@app/nucleo/estado/estado-perfil';
import { Accion } from '@app/nucleo/utilidades/accion';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { FechaCortaPipe } from '@app/compartido/pipes/fecha-corta.pipe';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { InterruptorComponent } from '@app/compartido/componentes/interruptor/interruptor.component';
import { PaginacionComponent } from '@app/compartido/componentes/paginacion/paginacion.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { PestanasComponent } from '@app/compartido/componentes/pestanas/pestanas.component';
const filtros = [
  { valor: 'todas', etiqueta: 'Todas' },
  { valor: 'pendientes', etiqueta: 'No leídas' },
  { valor: 'Negocio', etiqueta: 'Mi negocio' },
  { valor: 'Personal', etiqueta: 'Mi día a día' },
] as const;
type Filtro = (typeof filtros)[number]['valor'];
export function parametrosAvisos(filtro: Filtro) {
  const espacio: Espacio | undefined =
    filtro === 'Negocio' || filtro === 'Personal' ? filtro : undefined;
  return { noLeidas: filtro === 'pendientes' ? true : undefined, espacio, sortDir: 'desc' };
}
@Component({
  selector: 'g-notificaciones',
  templateUrl: './notificaciones.component.html',
  styleUrl: './notificaciones.component.scss',
  imports: [
    LucideDynamicIcon,
    FechaCortaPipe,
    ReactiveFormsModule,
    BotonComponent,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    EstadoConsultaComponent,
    EstadoVacioComponent,
    InterruptorComponent,
    PaginacionComponent,
    BotonIconoComponent,
    PestanasComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificacionesComponent {
  private readonly api = inject(NotificacionesService);
  private readonly exportaciones = inject(ExportacionesService);
  private readonly informes = inject(ServicioExportacion);
  private readonly modal = inject(ServicioModal);
  private readonly router = inject(Router);
  private readonly destruir = inject(DestroyRef);
  private readonly perfil = inject(EstadoPerfil);
  readonly avisos = inject(EstadoNotificaciones);
  readonly iconos = {
    leer: LucideCheck,
    todas: LucideCheckCheck,
    eliminar: LucideTrash2,
    descarga: LucideDownload,
  };
  readonly tipos: Record<TipoNotificacion, LucideIcon> = {
    StockBajo: LucidePackage,
    Agotado: LucideTriangleAlert,
    Entrega: LucideTruck,
    Vencimiento: LucideCalendarClock,
    Cobranza: LucideBanknote,
    Pago: LucideWallet,
    Presupuesto: LucideChartPie,
    Recordatorio: LucideBell,
  };
  readonly opciones = filtros;
  readonly filtro = signal<Filtro>('todas');
  readonly pagina = signal(1);
  readonly tamano = 8;
  readonly consulta = computed(() => ({
    ...parametrosAvisos(this.filtro()),
    page: this.pagina(),
    pageSize: this.tamano,
  }));
  readonly resultado = toSignal(
    toObservable(computed(() => ({ q: this.consulta(), revision: this.avisos.revision() }))).pipe(
      switchMap(({ q }) =>
        this.api.notificacionesListar(q).pipe(
          tap((p) => {
            if (q.page > Math.max(p.totalPages, 1)) this.pagina.set(Math.max(p.totalPages, 1));
          }),
          map((p) => ({ pagina: p, error: false })),
          startWith({ pagina: null, error: false }),
          catchError(() => of({ pagina: null, error: true })),
        ),
      ),
    ),
    { initialValue: { pagina: null, error: false } },
  );
  readonly accion = new Accion();
  readonly carga = new Accion();
  readonly guardado = new Accion();
  readonly preferencias = signal<AvisosDto | null>(null);
  readonly formulario = inject(NonNullableFormBuilder).group({
    notificaciones: true,
    stock: true,
    pedidos: true,
    vencimientos: true,
    presupuestos: true,
    pagos: true,
  });
  readonly controles = [
    { clave: 'notificaciones', nombre: 'Recibir notificaciones' },
    { clave: 'stock', nombre: 'Stock bajo y agotado' },
    { clave: 'pedidos', nombre: 'Entregas de pedidos' },
    { clave: 'vencimientos', nombre: 'Vencimientos y cobros' },
    { clave: 'presupuestos', nombre: 'Límites de presupuesto' },
    { clave: 'pagos', nombre: 'Pagos y recordatorios' },
  ] as const;
  readonly activo = toSignal(this.formulario.controls.notificaciones.valueChanges, {
    initialValue: true,
  });
  constructor() {
    this.cargar();
  }
  cargar() {
    this.guardado.limpiar();
    this.carga.ejecutar(this.api.notificacionesPreferencias(), (a) => this.aplicar(a));
  }
  private aplicar(avisos: AvisosDto) {
    this.formulario.patchValue(avisos);
    this.preferencias.set(avisos);
  }
  guardar() {
    this.guardado.ejecutar(
      this.api.notificacionesGuardarPreferencias({
        editarAvisos: { ...this.formulario.getRawValue(), rowVersion: this.preferencias()?.rowVersion },
      }),
      (avisos) => {
        this.aplicar(avisos);
        this.perfil.recargar();
      },
      'Preferencias de notificaciones guardadas.',
    );
  }
  filtrar(filtro: Filtro) {
    this.filtro.set(filtro);
    this.pagina.set(1);
  }
  private modificar(peticion: Observable<void>, mensaje?: string, ruta?: string) {
    this.accion.ejecutar(
      peticion,
      () => {
        this.avisos.actualizar();
        if (ruta) void this.router.navigateByUrl(ruta);
      },
      mensaje,
    );
  }
  leer(a: NotificacionDto, navegar = false) {
    if (a.leidaEn) {
      if (navegar) void this.router.navigateByUrl(a.ruta);
      return;
    }
    this.modificar(this.api.notificacionesLeer({ id: a.id }), undefined, navegar ? a.ruta : undefined);
  }
  todas() {
    this.modificar(
      this.api.notificacionesLeerTodas({ espacio: this.consulta().espacio }),
      'Notificaciones marcadas como leídas.',
    );
  }
  async eliminar(a: NotificacionDto) {
    if (
      (await this.modal.confirmar({
        titulo: '¿Eliminar notificación?',
        texto: '«' + a.titulo + '» dejará de aparecer en la bandeja.',
        peligro: true,
        icono: this.iconos.eliminar,
        confirmar: 'Eliminar',
      })) &&
      !this.destruir.destroyed
    ) {
      this.modificar(this.api.notificacionesEliminar({ id: a.id }), 'Notificación eliminada.');
    }
  }
  exportar() {
    const filtros = parametrosAvisos(this.filtro());
    void this.informes.abrir({
      titulo: 'Notificaciones',
      descargar: (formato) =>
        this.exportaciones.exportacionesNotificaciones({ ...filtros, formato }, 'response'),
    });
  }
}
