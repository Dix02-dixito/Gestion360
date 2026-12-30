import { ConsumoDto } from '@app/nucleo/api/model/consumoDto';
import { InsumoDto } from '@app/nucleo/api/model/insumoDto';
import { cantidadConUnidad } from '@app/nucleo/utilidades/abastecimiento';
import { centimos } from '@app/nucleo/utilidades/comercio';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Component, ChangeDetectionStrategy, input, computed } from '@angular/core';

@Component({
  selector: 'g-tabla-insumos',
  imports: [],
  templateUrl: './tabla-insumos.component.html',
  styleUrl: './tabla-insumos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TablaInsumosComponent {
  readonly insumos = input.required<readonly (InsumoDto | ConsumoDto)[]>();
  readonly dinero = moneda;
  readonly cantidad = cantidadConUnidad;
  readonly filas = computed(() =>
    this.insumos().map((i) => ({
      ...i,
      importe:
        'importe' in i
          ? i.importe
          : Math.round((centimos(i.cantidad) * centimos(i.costoUnitario)) / 100) / 100,
    })),
  );
}
