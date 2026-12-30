import { Component, ChangeDetectionStrategy, input, computed } from '@angular/core';
import { LucideDynamicIcon } from '@lucide/angular';
import { IndicadorVista } from '../../modelos/indicador';
import { porcentaje } from '@app/nucleo/utilidades/formatos';
@Component({
  selector: 'g-tarjeta-kpi',
  templateUrl: './tarjeta-kpi.component.html',
  styleUrl: './tarjeta-kpi.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TarjetaKpiComponent {
  readonly dato = input.required<IndicadorVista>();
  readonly variacion = computed(() => {
    const { variacion: v, inverso } = this.dato();
    if (v == null) return null;
    return {
      texto: (v > 0 ? '▲ ' : v < 0 ? '▼ ' : '') + porcentaje(Math.abs(v)),
      tono: v === 0 ? 'neutro' : (inverso ? v < 0 : v > 0) ? 'ok' : 'peligro',
    };
  });
}
