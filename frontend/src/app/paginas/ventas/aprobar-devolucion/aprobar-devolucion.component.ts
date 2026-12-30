import { Component, ChangeDetectionStrategy, inject, computed, effect } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { LucidePackageCheck } from '@lucide/angular';
import { of } from 'rxjs';
import { DevolucionDto } from '@app/nucleo/api/model/devolucionDto';
import { DevolucionesService } from '@app/nucleo/api/api/devoluciones.service';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import { Accion } from '@app/nucleo/utilidades/accion';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { ModalComponent } from '@app/compartido/componentes/modal/modal.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
@Component({
  selector: 'g-aprobar-devolucion',
  imports: [
    ReactiveFormsModule,
    ModalComponent,
    BotonComponent,
    ListaDetalleComponent,
    FormularioDinamicoComponent,
    AlertaComponent,
    EstadoConsultaComponent,
  ],
  templateUrl: './aprobar-devolucion.component.html',
  styleUrl: './aprobar-devolucion.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AprobarDevolucionComponent {
  readonly capa = inyectarCapa<DevolucionDto, boolean>();
  private readonly api = inject(DevolucionesService);
  private readonly servicio = inject(ServicioComercio);
  readonly accion = new Accion();
  readonly icono = LucidePackageCheck;
  readonly d = this.capa.datos;
  readonly reembolso = this.d.solucion === 'Reembolso' && this.d.monto > 0;
  readonly cuentas = consultaReactiva(
    () => null,
    () => (this.reembolso ? this.servicio.cuentas() : of([])),
  );
  readonly campo: Campo = {
    clave: 'cuentaId',
    etiqueta: 'Cuenta de origen',
    tipo: 'selector',
    obligatorio: this.reembolso,
  };
  readonly formulario = crearFormulario([this.campo]);
  private readonly valor = toSignal(this.formulario.valueChanges);
  readonly opciones = computed(() => [
    {
      ...this.campo,
      opciones: this.cuentas
        .datos()
        ?.map((c) => ({ valor: c.id, etiqueta: c.nombre + ' · ' + moneda(c.saldo) })),
    },
  ]);
  readonly insuficiente = computed(() => {
    const c = this.cuentas.datos()?.find((c) => c.id === this.valor()?.['cuentaId']);
    return !!c && c.saldo < this.d.monto;
  });
  readonly datos = [
    { etiqueta: 'Motivo', valor: this.d.motivo },
    {
      etiqueta: 'Solución',
      valor: this.d.solucion === 'NotaCredito' ? 'Nota de crédito' : this.d.solucion,
    },
    { etiqueta: 'Monto', valor: moneda(this.d.monto) },
    {
      etiqueta: 'Reingreso a inventario',
      valor: this.d.reingresarStock ? this.d.cantidad + ' unidades' : 'No',
    },
  ];
  constructor() {
    effect(() => this.capa.ocupada.set(this.accion.ocupada()));
  }
  aprobar() {
    this.formulario.markAllAsTouched();
    if (!this.cuentas.datos() || this.formulario.invalid || this.insuficiente()) return;
    const cuentaId = this.reembolso ? String(this.formulario.getRawValue()['cuentaId']) : null;
    this.accion.ejecutar(
      this.api.devolucionesAprobar(
        { id: this.d.id, aprobacion: { cuentaId, rowVersion: this.d.rowVersion } },
        'body',
        false,
        { context: contextoFormulario(this.formulario) },
      ),
      () => this.capa.cerrar(true),
      'Devolución aprobada.',
    );
  }
}
