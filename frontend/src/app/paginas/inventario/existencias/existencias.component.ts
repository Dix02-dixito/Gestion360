import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideSlidersHorizontal } from '@lucide/angular';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TablaProductosComponent } from '@app/compartido/componentes/tabla-productos/tabla-productos.component';
@Component({
  selector: 'g-existencias',
  templateUrl: './existencias.component.html',
  imports: [RouterLink, LucideDynamicIcon, EncabezadoPaginaComponent, TablaProductosComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExistenciasComponent {
  readonly icono = LucideSlidersHorizontal;
}
