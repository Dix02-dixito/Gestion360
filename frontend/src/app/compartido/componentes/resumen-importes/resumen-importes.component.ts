import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { Importes } from '@app/nucleo/utilidades/comercio';
import { moneda } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-resumen-importes',
  imports: [],
  templateUrl: './resumen-importes.component.html',
  styleUrl: './resumen-importes.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResumenImportesComponent {
  readonly datos = input.required<Importes>();
  readonly dinero = moneda;
}
