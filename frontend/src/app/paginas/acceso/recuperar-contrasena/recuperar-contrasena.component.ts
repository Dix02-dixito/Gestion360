import { PasosComponent } from '@app/compartido/componentes/pasos/pasos.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideArrowLeft } from '@lucide/angular';
import { finalize, Observable, tap } from 'rxjs';
import { ServicioAutenticacion } from '@app/nucleo/autenticacion/servicio-autenticacion';
import {
  contextoFormulario,
  mensajeError,
  SILENCIOSO,
} from '@app/nucleo/autenticacion/interceptor-errores';
import { contrasena } from '@app/nucleo/utilidades/validadores';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
@Component({
  selector: 'g-recuperar-contrasena',
  templateUrl: './recuperar-contrasena.component.html',
  styleUrl: './recuperar-contrasena.component.scss',
  imports: [BotonComponent, PasosComponent, ReactiveFormsModule, RouterLink, LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RecuperarContrasenaComponent {
  private readonly acceso = inject(ServicioAutenticacion);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly destruir = inject(DestroyRef);
  private token = '';
  readonly paso = signal(0);
  readonly etapas = ['Correo', 'Código', 'Contraseña'];
  readonly ocupado = signal(false);
  readonly error = signal('');
  readonly volver = LucideArrowLeft;
  readonly formulario = inject(NonNullableFormBuilder).group({
    correo: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    codigo: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
    nuevaPassword: ['', [Validators.required, contrasena, Validators.maxLength(128)]],
  });
  readonly pasos = [
    {
      campo: 'correo',
      titulo: 'Recuperar contraseña',
      ayuda: 'Te enviaremos un código de seis dígitos a tu correo.',
      etiqueta: 'Correo electrónico',
      tipo: 'email',
      boton: 'Enviar código',
      mensaje: 'Ingresa un correo válido.',
      autocompletar: 'email',
    },
    {
      campo: 'codigo',
      titulo: 'Verifica tu correo',
      ayuda: 'Ingresa el código que recibiste. Vence en 10 minutos.',
      etiqueta: 'Código de verificación',
      tipo: 'text',
      boton: 'Verificar código',
      mensaje: 'Ingresa los seis dígitos.',
      autocompletar: 'one-time-code',
    },
    {
      campo: 'nuevaPassword',
      titulo: 'Crea una nueva contraseña',
      ayuda: 'Usa al menos 8 caracteres con letras y números.',
      etiqueta: 'Nueva contraseña',
      tipo: 'password',
      boton: 'Guardar contraseña',
      mensaje: 'Usa entre 8 y 128 caracteres con letras y números.',
      autocompletar: 'new-password',
    },
  ] as const;
  enviar(reenviar = false) {
    if (this.ocupado()) return;
    const indice = reenviar ? 0 : this.paso();
    if (indice >= this.pasos.length) return;
    const campo = this.formulario.controls[this.pasos[indice].campo];
    campo.markAsTouched();
    if (campo.invalid) return;
    this.ocupado.set(true);
    this.error.set('');
    const { correo, codigo, nuevaPassword } = this.formulario.getRawValue();
    const contexto = contextoFormulario(this.formulario).set(SILENCIOSO, true);
    const peticion: Observable<unknown> =
      indice === 0
        ? this.acceso.solicitar(correo, contexto)
        : indice === 1
          ? this.acceso
              .verificar(correo, codigo, contexto)
              .pipe(tap((r) => (this.token = r.tokenRestablecimiento)))
          : this.acceso.restablecer(correo, this.token, nuevaPassword, contexto);
    peticion
      .pipe(
        takeUntilDestroyed(this.destruir),
        finalize(() => this.ocupado.set(false)),
      )
      .subscribe({
        next: () => {
          if (reenviar) {
            this.formulario.controls.codigo.reset();
            this.avisos.mostrar('Código reenviado.');
          }
          if (indice === 2) {
            this.token = '';
            this.formulario.reset();
          }
          this.paso.set(indice + 1);
        },
        error: (e: unknown) => this.error.set(mensajeError(e)),
      });
  }
}
