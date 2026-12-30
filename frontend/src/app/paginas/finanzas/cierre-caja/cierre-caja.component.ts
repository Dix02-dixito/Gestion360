import { ModalComponent } from '@app/compartido/componentes/modal/modal.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ChangeDetectionStrategy, Component, computed, inject, effect } from '@angular/core';
import { LucideCalculator } from '@lucide/angular';
import { ReactiveFormsModule } from '@angular/forms';
import { CierreDto } from '@app/nucleo/api/model/cierreDto';
import { CajaService } from '@app/nucleo/api/api/caja.service';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { campoNumero } from '@app/nucleo/utilidades/abastecimiento';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';

import { toSignal } from '@angular/core/rxjs-interop';
import { campoCuenta, arqueo } from '@app/nucleo/utilidades/finanzas';

@Component({
  selector: 'g-cierre-caja',
  imports: [
    ModalComponent,
    FormularioDinamicoComponent,
    ListaDetalleComponent,
    AlertaComponent,
    EstadoVacioComponent,
    EstadoConsultaComponent,
    BotonComponent,
    ReactiveFormsModule,
  ],
  templateUrl: './cierre-caja.component.html',
  styleUrl: './cierre-caja.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CierreCajaComponent {
  readonly capa = inyectarCapa<void, CierreDto>();
  private readonly api = inject(CajaService);
  private readonly comercio = inject(ServicioComercio);
  readonly accion = new Accion();
  readonly icono = LucideCalculator;
  readonly consulta = consultaReactiva(
    () => null,
    () => this.comercio.cuentas(),
  );
  readonly campos = computed<Campo[]>(() => [
    campoCuenta(this.consulta.datos() ?? []),
    { ...campoNumero('contado', 'Monto contado (S/)', null), ancho: 'completo' },
    {
      clave: 'observacion',
      etiqueta: 'Observación',
      tipo: 'area',
      maximoCaracteres: 240,
      ejemplo: 'Explica cualquier diferencia de caja',
    },
  ]);
  readonly formulario = crearFormulario(this.campos());
  private readonly valor = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.value,
  });
  private readonly cuenta = computed(() =>
    this.consulta.datos()?.find((c) => c.id === this.valor()['cuentaId']),
  );
  readonly resumen = computed(() => {
    const cuenta = this.cuenta(),
      contado = this.valor()['contado'];
    if (!cuenta) return null;
    const resultado =
      typeof contado === 'number' && contado >= 0 && this.formulario.controls['contado'].valid
        ? arqueo(cuenta.saldo, contado)
        : null;
    return {
      datos: [
        { etiqueta: 'Saldo esperado', valor: moneda(cuenta.saldo) },
        { etiqueta: 'Diferencia', valor: resultado ? moneda(resultado.diferencia) : '—' },
      ],
      resultado,
    };
  });
  constructor() {
    effect(() => this.capa.ocupada.set(this.accion.ocupada()));
  }
  actualizar() {
    this.accion.limpiar();
    this.consulta.recargar();
  }
  guardar() {
    this.formulario.markAllAsTouched();
    const c = this.cuenta(),
      f = this.formulario.getRawValue();
    if (!c || this.formulario.invalid || this.accion.conflicto()) return;
    const cerrarCaja = {
      cuentaId: c.id,
      contado: Number(f['contado']),
      observacion: String(f['observacion']).trim() || null,
      rowVersion: c.rowVersion,
    };
    this.accion.ejecutar(
      this.api.cajaCerrar({ cerrarCaja }, 'body', false, {
        context: contextoFormulario(this.formulario),
      }),
      (r) => this.capa.cerrar(r),
      'Cierre de caja registrado',
    );
  }
}
