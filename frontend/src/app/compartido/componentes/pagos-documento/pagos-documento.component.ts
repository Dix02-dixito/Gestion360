import { Component, ChangeDetectionStrategy, computed, input } from '@angular/core';
import { CobroDto } from '@app/nucleo/api/model/cobroDto';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { fechaHora } from '@app/nucleo/utilidades/comercio';
import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
import { ElementoListaComponent } from '@app/compartido/componentes/elemento-lista/elemento-lista.component';
@Component({
  selector: 'g-pagos-documento',
  imports: [BarraProgresoComponent, ElementoListaComponent],
  templateUrl: './pagos-documento.component.html',
  styleUrl: './pagos-documento.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PagosDocumentoComponent {
  readonly pagos = input.required<readonly CobroDto[]>();
  readonly total = input.required<number>();
  readonly saldo = input.required<number>();
  readonly cancelado = input(false);
  readonly dinero = moneda;
  readonly fecha = fechaHora;
  readonly progreso = computed(() => (this.total() > 0 ? (1 - this.saldo() / this.total()) * 100 : 100));
  readonly pagado = computed(() => moneda(this.total() - this.saldo()));
}
