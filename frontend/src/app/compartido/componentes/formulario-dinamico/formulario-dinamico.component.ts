import { SoloNumerosDirective } from '../../directivas/solo-numeros.directive';
import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { Campo, Formulario } from '../../modelos/campo';
import { CampoFormularioComponent } from '../campo-formulario/campo-formulario.component';
import { InterruptorComponent } from '../interruptor/interruptor.component';
@Component({
  selector: 'g-formulario-dinamico',
  templateUrl: './formulario-dinamico.component.html',
  styleUrl: './formulario-dinamico.component.scss',
  imports: [SoloNumerosDirective, ReactiveFormsModule, CampoFormularioComponent, InterruptorComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormularioDinamicoComponent {
  readonly campos = input.required<readonly Campo[]>();
  readonly formulario = input.required<Formulario>();
  readonly enviado = input(false);
  readonly prefijo = 'campo-' + crypto.randomUUID();
  readonly tipos: Record<string, string> = {
    correo: 'email',
    telefono: 'tel',
    fecha: 'date',
    'fecha-hora': 'datetime-local',
    color: 'color',
    password: 'password',
  };
}
