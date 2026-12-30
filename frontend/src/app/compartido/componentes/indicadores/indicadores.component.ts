import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { TarjetaKpiComponent } from '@app/compartido/componentes/tarjeta-kpi/tarjeta-kpi.component';
@Component({
  selector: 'g-indicadores',
  imports: [TarjetaKpiComponent],
  templateUrl: './indicadores.component.html',
  styleUrl: './indicadores.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IndicadoresComponent {
  readonly datos = input.required<readonly IndicadorVista[]>();
}
