import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { NotificacionToastComponent } from './compartido/componentes/notificacion-toast/notificacion-toast.component';
@Component({
  selector: 'g-raiz',
  imports: [RouterOutlet, NotificacionToastComponent],
  templateUrl: './raiz.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RaizComponent {}
