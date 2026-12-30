import { configuracionIconos } from '@app/nucleo/utilidades/iconos';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { LucideDynamicIcon, LucideCircleCheck, LucideTriangleAlert, LucideX } from '@lucide/angular';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
@Component({
  providers: [configuracionIconos],
  selector: 'g-notificacion-toast',
  templateUrl: './notificacion-toast.component.html',
  styleUrl: './notificacion-toast.component.scss',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificacionToastComponent {
  readonly servicio = inject(ServicioNotificacionesToast);
  readonly iconos = { ok: LucideCircleCheck, peligro: LucideTriangleAlert, cerrar: LucideX };
}
