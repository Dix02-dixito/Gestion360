import { configuracionIconos } from '@app/nucleo/utilidades/iconos';
import { EstadoNotificaciones } from '@app/nucleo/estado/estado-notificaciones';
import { EstadoPerfil } from '@app/nucleo/estado/estado-perfil';
import { CdkTrapFocus } from '@angular/cdk/a11y';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, fromEvent, map } from 'rxjs';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { LucideLogOut } from '@lucide/angular';
import { EstadoTablas } from '@app/nucleo/estado/estado-tablas';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import { EstadoEspacio } from '@app/nucleo/estado/estado-espacio';
import { BarraSuperiorComponent } from '../barra-superior/barra-superior.component';
import { MenuLateralComponent } from '../menu-lateral/menu-lateral.component';
@Component({
  selector: 'g-estructura-principal',
  templateUrl: './estructura-principal.component.html',
  styleUrl: './estructura-principal.component.scss',
  imports: [RouterOutlet, BarraSuperiorComponent, MenuLateralComponent, CdkTrapFocus],
  providers: [configuracionIconos, EstadoNotificaciones, EstadoPerfil],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.plegado]': 'plegado()',
    '[class.abierto]': 'abierto()',
    '(document:keydown.escape)': 'abierto.set(false)',
  },
})
export class EstructuraPrincipalComponent {
  private readonly acceso = inject(ServicioAutenticacion);
  private readonly modal = inject(ServicioModal);
  private readonly tablas = inject(EstadoTablas);
  private readonly pantalla = matchMedia('(max-width: 960px)');
  readonly movil = toSignal(
    fromEvent<MediaQueryListEvent>(this.pantalla, 'change').pipe(map((e) => e.matches)),
    { initialValue: this.pantalla.matches },
  );
  readonly plegado = signal(localStorage.getItem('gestion360.plegado') === '1');
  readonly abierto = signal(false);
  constructor() {
    const espacio = inject(EstadoEspacio);
    document.body.dataset['espacio'] = espacio.actual();
    inject(Router)
      .events.pipe(
        filter((e) => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.abierto.set(false);
        document.body.dataset['espacio'] = espacio.actual();
      });
  }
  alternar() {
    this.plegado.update((valor) => !valor);
    localStorage.setItem('gestion360.plegado', this.plegado() ? '1' : '0');
  }
  async confirmarSalida() {
    if (
      await this.modal.confirmar({
        titulo: '¿Cerrar sesión?',
        texto: 'Para volver a acceder a tu cuenta tendrás que iniciar sesión.',
        icono: LucideLogOut,
        peligro: true,
        confirmar: 'Cerrar sesión',
      })
    ) {
      this.tablas.limpiar();
      this.acceso.salir();
    }
  }
}
