import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { LucideFactory } from '@lucide/angular';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ModalComponent } from '@app/compartido/componentes/modal/modal.component';
import { ResultadoProduccionComponent } from '@app/compartido/componentes/resultado-produccion/resultado-produccion.component';
import { ResultadoProduccion } from '@app/compartido/modelos/resultado-produccion';
import { LotesService } from '@app/nucleo/api/api/lotes.service';
import { LoteDto } from '@app/nucleo/api/model/loteDto';
import { LoteResumenDto } from '@app/nucleo/api/model/loteResumenDto';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { Accion } from '@app/nucleo/utilidades/accion';

@Component({
  selector: 'g-terminar-lote',
  imports: [
    ModalComponent,
    ResultadoProduccionComponent,
    AlertaComponent,
    BotonComponent,
    ReactiveFormsModule,
  ],
  templateUrl: './terminar-lote.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TerminarLoteComponent {
  readonly capa = inyectarCapa<LoteResumenDto, LoteDto>();
  readonly lote = this.capa.datos;
  private readonly api = inject(LotesService);
  readonly accion = new Accion();
  readonly resultado = new ResultadoProduccion(this.lote.unidadesPlanificadas);
  readonly icono = LucideFactory;
  constructor() {
    effect(() => this.capa.ocupada.set(this.accion.ocupada()));
  }
  guardar() {
    const resultadoLote = this.resultado.preparar(this.lote.unidadesPlanificadas, this.lote.rowVersion);
    if (!resultadoLote) return;
    this.accion.ejecutar(
      this.api.lotesTerminar({ id: this.lote.id, resultadoLote }, 'body', false, {
        context: contextoFormulario(this.resultado.formulario),
      }),
      (l) => this.capa.cerrar(l),
      'Lote terminado. Inventario actualizado.',
    );
  }
}
