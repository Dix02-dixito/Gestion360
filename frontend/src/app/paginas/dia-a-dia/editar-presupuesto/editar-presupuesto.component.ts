import { ModalComponent } from '@app/compartido/componentes/modal/modal.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ChangeDetectionStrategy, Component, computed, inject, effect } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { PresupuestoDto } from '@app/nucleo/api/model/presupuestoDto';
import { PresupuestosService } from '@app/nucleo/api/api/presupuestos.service';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { campoNumero } from '@app/nucleo/utilidades/abastecimiento';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { toSignal } from '@angular/core/rxjs-interop';

@Component({
  selector: 'g-editar-presupuesto',
  imports: [
    ModalComponent,
    FormularioDinamicoComponent,
    ListaDetalleComponent,
    AlertaComponent,
    BotonComponent,
    ReactiveFormsModule,
  ],
  templateUrl: './editar-presupuesto.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditarPresupuestoComponent {
  readonly capa = inyectarCapa<PresupuestoDto, boolean>();
  private readonly api = inject(PresupuestosService);
  readonly accion = new Accion();
  readonly p = this.capa.datos;
  readonly campos: Campo[] = [
    { ...campoNumero('monto', 'Presupuesto (S/)', this.p.presupuesto ?? null), ancho: 'completo' },
  ];
  readonly formulario = crearFormulario(this.campos);
  readonly valor = toSignal(this.formulario.valueChanges, { initialValue: this.formulario.value });
  readonly detalle = computed(() => [
    { etiqueta: 'Gastado', valor: moneda(this.p.gastado) },
    { etiqueta: 'Disponible', valor: moneda(Number(this.valor()['monto']) - this.p.gastado) },
  ]);
  constructor() {
    effect(() => this.capa.ocupada.set(this.accion.ocupada()));
  }
  guardar() {
    this.formulario.markAllAsTouched();
    if (this.formulario.invalid || this.accion.conflicto()) return;
    const { categoriaId, anio, mes, rowVersion } = this.p;
    this.accion.ejecutar(
      this.api.presupuestosGuardar(
        {
          categoriaId,
          datosPresupuesto: { anio, mes, rowVersion, monto: Number(this.valor()['monto']) },
        },
        'body',
        false,
        { context: contextoFormulario(this.formulario) },
      ),
      () => this.capa.cerrar(true),
      'Presupuesto actualizado',
    );
  }
}
