import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { Carrito } from '@app/compartido/modelos/carrito';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { LucideTrash2, LucideShoppingCart } from '@lucide/angular';
import { MiniaturaProductoComponent } from '@app/compartido/componentes/miniatura-producto/miniatura-producto.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { SelectorCantidadComponent } from '@app/compartido/componentes/selector-cantidad/selector-cantidad.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
@Component({
  selector: 'g-editor-lineas',
  imports: [
    MiniaturaProductoComponent,
    BotonIconoComponent,
    SelectorCantidadComponent,
    EstadoVacioComponent,
  ],
  templateUrl: './editor-lineas.component.html',
  styleUrl: './editor-lineas.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditorLineasComponent {
  readonly carrito = input.required<Carrito>();
  readonly quitar = LucideTrash2;
  readonly icono = LucideShoppingCart;
  readonly dinero = moneda;
}
