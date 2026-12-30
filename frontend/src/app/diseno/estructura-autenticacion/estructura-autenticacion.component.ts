import { configuracionIconos } from '@app/nucleo/utilidades/iconos';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { LucideDynamicIcon, LucideTrendingUp, LucideWallet, LucideShieldCheck } from '@lucide/angular';
import { MarcaComponent } from '@app/compartido/componentes/marca/marca.component';
@Component({
  providers: [configuracionIconos],
  selector: 'g-estructura-autenticacion',
  templateUrl: './estructura-autenticacion.component.html',
  styleUrl: './estructura-autenticacion.component.scss',
  imports: [RouterOutlet, MarcaComponent, LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EstructuraAutenticacionComponent {
  readonly iconos = { ventas: LucideTrendingUp, ahorro: LucideWallet, seguro: LucideShieldCheck };
  readonly anio = new Date().getFullYear();
  constructor() {
    document.body.dataset['espacio'] = 'negocio';
  }
}
