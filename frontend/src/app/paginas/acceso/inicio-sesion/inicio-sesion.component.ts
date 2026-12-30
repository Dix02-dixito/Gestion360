import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  LucideDynamicIcon,
  LucideEye,
  LucideEyeOff,
  LucideMail,
  LucideLockKeyhole,
  LucideArrowRight,
} from '@lucide/angular';
import { finalize } from 'rxjs';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import {
  contextoFormulario,
  mensajeError,
  SILENCIOSO,
} from '@app/nucleo/autenticacion/interceptor-errores';

@Component({
  selector: 'g-inicio-sesion',
  templateUrl: './inicio-sesion.component.html',
  styleUrl: './inicio-sesion.component.scss',
  imports: [BotonComponent, LucideDynamicIcon, ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InicioSesionComponent {
  private readonly acceso = inject(ServicioAutenticacion);
  private readonly destruir = inject(DestroyRef);
  private readonly ruta = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly iconos = {
    correo: LucideMail,
    clave: LucideLockKeyhole,
    ver: LucideEye,
    ocultar: LucideEyeOff,
    entrar: LucideArrowRight,
  };
  readonly mostrar = signal(false);
  readonly ocupado = signal(false);
  readonly error = signal('');
  readonly formulario = inject(NonNullableFormBuilder).group({
    correo: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    password: ['', [Validators.required, Validators.maxLength(128)]],
    recordar: false,
  });
  readonly campos = this.formulario.controls;
  enviar() {
    if (this.ocupado()) return;
    this.formulario.markAllAsTouched();
    if (this.formulario.invalid) return;
    this.error.set('');
    this.ocupado.set(true);
    const { correo, password, recordar } = this.formulario.getRawValue();
    this.acceso
      .iniciar(
        { correo: correo.trim(), password },
        recordar,
        contextoFormulario(this.formulario).set(SILENCIOSO, true),
      )
      .pipe(
        takeUntilDestroyed(this.destruir),
        finalize(() => this.ocupado.set(false)),
      )
      .subscribe({
        next: () => {
          const volver = this.ruta.snapshot.queryParamMap.get('volver');
          void this.router.navigate(['/inicio'], {
            queryParams: { volver: volver === '/inicio' ? null : volver },
            replaceUrl: true,
          });
        },
        error: (error: unknown) => this.error.set(mensajeError(error)),
      });
  }
}
