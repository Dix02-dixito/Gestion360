import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideSlidersHorizontal } from '@lucide/angular';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { TablaMovimientosComponent } from '@app/compartido/componentes/tabla-movimientos/tabla-movimientos.component';
@Component({
  selector: 'g-movimientos-inventario',
  templateUrl: './movimientos-inventario.component.html',
  imports: [
    RouterLink,
    LucideDynamicIcon,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    TablaMovimientosComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MovimientosInventarioComponent {
  readonly icono = LucideSlidersHorizontal;
}
