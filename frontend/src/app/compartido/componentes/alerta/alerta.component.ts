import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import {
  LucideDynamicIcon,
  LucideCircleCheck,
  LucideTriangleAlert,
  LucideInfo,
  LucideOctagonAlert,
} from '@lucide/angular';
import { Tono } from '../../modelos/opcion-select';
@Component({
  selector: 'g-alerta',
  templateUrl: './alerta.component.html',
  styleUrl: './alerta.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AlertaComponent {
  readonly tono = input<Tono>('acento');
  readonly iconos = {
    ok: LucideCircleCheck,
    peligro: LucideOctagonAlert,
    aviso: LucideTriangleAlert,
    acento: LucideInfo,
  };
}
