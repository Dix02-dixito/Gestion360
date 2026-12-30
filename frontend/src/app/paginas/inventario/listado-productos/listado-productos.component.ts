import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucidePlus } from '@lucide/angular';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TablaProductosComponent } from '@app/compartido/componentes/tabla-productos/tabla-productos.component';
@Component({
  selector: 'g-listado-productos',
  templateUrl: './listado-productos.component.html',
  imports: [RouterLink, LucideDynamicIcon, EncabezadoPaginaComponent, TablaProductosComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListadoProductosComponent {
  readonly icono = LucidePlus;
}
