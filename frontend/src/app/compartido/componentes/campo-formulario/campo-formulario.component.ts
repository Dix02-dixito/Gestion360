import { Component, ChangeDetectionStrategy, input, computed } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { switchMap } from 'rxjs';
@Component({
  selector: 'g-campo-formulario',
  templateUrl: './campo-formulario.component.html',
  styleUrl: './campo-formulario.component.scss',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CampoFormularioComponent {
  readonly etiqueta = input.required<string>();
  readonly identificador = input.required<string>();
  readonly control = input.required<AbstractControl>();
  readonly obligatorio = input(false);
  readonly ayuda = input('');
  readonly enviado = input(false);
  private readonly eventos = toSignal(toObservable(this.control).pipe(switchMap((c) => c.events)));
  readonly error = computed(() => {
    this.eventos();
    const control = this.control();
    if (!control.invalid || !(control.touched || this.enviado())) return '';
    if (control.hasError('servidor')) return String(control.getError('servidor'));
    if (control.hasError('required')) return 'Este campo es obligatorio.';
    if (control.hasError('email')) return 'Ingresa un correo válido.';
    if (control.hasError('ruc')) return 'El RUC debe contener 11 dígitos.';
    if (control.hasError('distintas')) return 'Las contraseñas no coinciden.';
    if (control.hasError('precio')) return 'El precio debe ser mayor que el costo.';
    if (control.hasError('entero')) return 'Ingresa un número entero.';
    if (control.hasError('decimales')) return 'Usa como máximo dos decimales.';
    if (control.hasError('min')) return 'El mínimo es ' + control.getError('min').min + '.';
    if (control.hasError('max')) return 'El máximo es ' + control.getError('max').max + '.';
    if (control.hasError('maxlength'))
      return 'Usa hasta ' + control.getError('maxlength').requiredLength + ' caracteres.';
    if (control.hasError('futura')) return 'La fecha no puede ser futura.';
    if (control.hasError('mismaCuenta')) return 'Elige una cuenta distinta de la de origen.';
    if (control.hasError('saldo')) return 'Saldo insuficiente en la cuenta de origen.';
    if (control.hasError('contrasena')) return 'Usa al menos 8 caracteres con letras y números.';
    return 'Revisa el valor ingresado.';
  });
}
