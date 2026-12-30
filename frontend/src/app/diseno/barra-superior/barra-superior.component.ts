import { MenuDesplegableComponent } from '@app/compartido/componentes/menu-desplegable/menu-desplegable.component';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import {
  LucideDynamicIcon,
  LucideMenu,
  LucideSearch,
  LucideBell,
  LucideSettings,
  LucideStore,
  LucideWallet,
  LucideCalendarDays,
  LucideChevronDown,
  LucideUserRound,
  LucideArrowLeftRight,
  LucideLayoutGrid,
  LucideLogOut,
  LucideCheck,
} from '@lucide/angular';
import {
  catchError,
  combineLatest,
  distinctUntilChanged,
  filter,
  map,
  of,
  startWith,
  switchMap,
  timer,
} from 'rxjs';
import { EstadoPerfil } from '@app/nucleo/estado/estado-perfil';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { EstadoNotificaciones } from '@app/nucleo/estado/estado-notificaciones';

import { Resultados, ServicioBusqueda } from '@app/nucleo/servicios/servicio-busqueda';
import { NotificacionDto } from '@app/nucleo/api/model/notificacionDto';

type Menu = 'busqueda' | 'avisos' | 'avatar' | 'periodo';
@Component({
  selector: 'g-barra-superior',
  templateUrl: './barra-superior.component.html',
  styleUrl: './barra-superior.component.scss',
  imports: [LucideDynamicIcon, MenuDesplegableComponent, RouterLink, ReactiveFormsModule],

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BarraSuperiorComponent {
  private readonly router = inject(Router);
  private readonly buscador = inject(ServicioBusqueda);
  private readonly destruir = inject(DestroyRef);
  readonly abrirMovil = output<void>();
  readonly salir = output<void>();
  readonly avisos = inject(EstadoNotificaciones);
  readonly espacio = inject(EstadoEspacio);
  readonly periodo = inject(EstadoPeriodo);
  readonly iconos = {
    menu: LucideMenu,
    buscar: LucideSearch,
    avisos: LucideBell,
    config: LucideSettings,
    negocio: LucideStore,
    personal: LucideWallet,
    calendario: LucideCalendarDays,
    flecha: LucideChevronDown,
    perfil: LucideUserRound,
    cambiar: LucideArrowLeftRight,
    indice: LucideLayoutGrid,
    salir: LucideLogOut,
    check: LucideCheck,
  };
  readonly espacios = [
    { id: 'negocio', texto: 'Mi negocio' },
    { id: 'personal', texto: 'Mi día a día' },
  ] as const;
  readonly usuario = inject(EstadoPerfil);
  readonly perfil = this.usuario.datos;
  readonly menu = signal<Menu | null>(null);
  readonly origen = signal<HTMLElement | null>(null);
  readonly desplegable = viewChild.required(MenuDesplegableComponent);
  readonly consulta = new FormControl('', { nonNullable: true });
  readonly resultados = toSignal(
    combineLatest([
      this.consulta.valueChanges.pipe(
        startWith(''),
        map((texto) => texto.trim()),
        distinctUntilChanged(),
      ),
      toObservable(this.periodo.seleccionado),
      toObservable(this.espacio.actual),
    ]).pipe(
      switchMap(([texto, periodo]) =>
        !texto
          ? of([])
          : timer(300).pipe(
              switchMap(() => this.buscador.buscar(texto, periodo.id)),
              startWith(null),
              catchError(() => of('error' as const)),
            ),
      ),
    ),
    { initialValue: [] as Resultados[] },
  );
  constructor() {
    this.router.events
      .pipe(
        filter((e) => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.cerrar();
        this.consulta.reset();
      });
    toObservable(this.espacio.actual)
      .pipe(
        switchMap(() => timer(0, 60000)),
        switchMap(() => this.avisos.consultar()),
        takeUntilDestroyed(),
      )
      .subscribe();
  }
  abrir(menu: Menu, origen: HTMLElement) {
    this.origen.set(origen);
    this.menu.set(this.menu() === menu && menu !== 'busqueda' ? null : menu);
  }
  buscar(campo: HTMLInputElement) {
    if (campo.value.trim()) this.abrir('busqueda', campo);
    else this.cerrar();
  }
  cerrar() {
    this.menu.set(null);
  }
  abrirAviso(aviso: NotificacionDto) {
    this.avisos.leer(aviso.id).pipe(takeUntilDestroyed(this.destruir)).subscribe();
    this.cerrar();
    void this.router.navigateByUrl(aviso.ruta);
  }
  actualizarAvisos() {
    this.avisos.consultar().pipe(takeUntilDestroyed(this.destruir)).subscribe();
  }
}
