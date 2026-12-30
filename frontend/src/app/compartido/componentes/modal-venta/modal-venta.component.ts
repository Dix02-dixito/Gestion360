import { Component, ChangeDetectionStrategy, inject, computed, effect } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { LucideWallet } from '@lucide/angular';
import { CrearVenta } from '@app/nucleo/api/model/crearVenta';
import { VentaDto } from '@app/nucleo/api/model/ventaDto';
import { MetodoPago } from '@app/nucleo/api/model/metodoPago';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { Accion } from '@app/nucleo/utilidades/accion';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { campoMetodo, finDiaLima, importeValido, liquidacion } from '@app/nucleo/utilidades/comercio';
import { diaLima } from '@app/compartido/modelos/calendario';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
export interface CobroVenta {
  borrador: Pick<CrearVenta, 'items' | 'clienteId' | 'descuento'>;
  total: number;
  cliente: string;
  credito: boolean;
}
import { ModalComponent } from '@app/compartido/componentes/modal/modal.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
@Component({
  selector: 'g-modal-venta',
  imports: [
    ReactiveFormsModule,
    ModalComponent,
    BotonComponent,
    FormularioDinamicoComponent,
    AlertaComponent,
    EstadoConsultaComponent,
  ],
  templateUrl: './modal-venta.component.html',
  styleUrl: './modal-venta.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModalVentaComponent {
  readonly capa = inyectarCapa<CobroVenta, VentaDto>();
  readonly datos = this.capa.datos;
  readonly icono = LucideWallet;
  readonly dinero = moneda;
  private readonly servicio = inject(ServicioComercio);
  readonly accion = new Accion();
  readonly consulta = consultaReactiva(
    () => null,
    () => this.servicio.campoCuenta(),
  );
  readonly vencimiento: Campo = {
    clave: 'vencimiento',
    tipo: 'fecha',
    etiqueta: 'Fecha de vencimiento',
    ayuda: 'Si se deja en blanco, vence en 30 días.',
    validadores: [
      (c) =>
        c.value && c.value < diaLima(new Date())
          ? { servidor: 'El vencimiento no puede estar en el pasado.' }
          : null,
    ],
  };
  readonly importe: Campo = {
    clave: 'montoRecibido',
    etiqueta: 'Monto recibido (S/)',
    tipo: 'numero',
    obligatorio: true,
    min: 0,
    inicial: this.datos.total,
    validadores: [importeValido],
  };
  readonly formulario = crearFormulario([
    campoMetodo,
    { clave: 'cuentaId', etiqueta: 'Cuenta', obligatorio: true },
    this.importe,
    this.vencimiento,
  ]);
  private readonly valor = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.getRawValue(),
  });
  readonly resumen = computed(() => {
    const v = this.valor();
    return liquidacion(
      this.datos.total,
      Number(v['montoRecibido']),
      this.metodo(v['metodo']),
      this.datos.credito,
      !!this.datos.borrador.clienteId,
    );
  });
  readonly campos = computed<Campo[]>(() => {
    const cuenta = this.consulta.datos();
    const r = this.resumen();
    return cuenta
      ? [campoMetodo, cuenta, this.importe, ...(r.saldo > 0 && !r.error ? [this.vencimiento] : [])]
      : [];
  });
  constructor() {
    effect(() => this.capa.ocupada.set(this.accion.ocupada()));
  }
  private metodo(valor: unknown) {
    return Object.values(MetodoPago).find((m) => m === valor) ?? 'Efectivo';
  }
  guardar() {
    this.formulario.markAllAsTouched();
    const f = this.formulario.getRawValue(),
      r = this.resumen();
    if (!r.saldo) this.formulario.controls['vencimiento'].reset('');
    if (!this.consulta.datos() || this.formulario.invalid || r.error || this.accion.ocupada()) return;
    const crearVenta: CrearVenta = {
      ...this.datos.borrador,
      metodo: this.metodo(f['metodo']),
      cuentaId: String(f['cuentaId']),
      montoRecibido: Number(f['montoRecibido']),
      vencimiento: r.saldo && f['vencimiento'] ? finDiaLima(String(f['vencimiento'])) : null,
    };
    this.accion.ejecutar(
      this.servicio.ventas.ventasCrear({ crearVenta }, 'body', false, {
        context: contextoFormulario(this.formulario),
      }),
      (v) => this.capa.cerrar(v),
    );
  }
}
