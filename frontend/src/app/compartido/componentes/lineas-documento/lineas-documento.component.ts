import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { LineaPedidoDto } from '@app/nucleo/api/model/lineaPedidoDto';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { MiniaturaProductoComponent } from '@app/compartido/componentes/miniatura-producto/miniatura-producto.component';
@Component({
  selector: 'g-lineas-documento',
  imports: [MiniaturaProductoComponent],
  templateUrl: './lineas-documento.component.html',
  styleUrl: './lineas-documento.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LineasDocumentoComponent {
  readonly lineas = input.required<readonly LineaPedidoDto[]>();
  readonly dinero = moneda;
}
