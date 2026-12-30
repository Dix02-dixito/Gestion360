import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { ReactiveFormsModule } from '@angular/forms';
import {
  Component,
  ChangeDetectionStrategy,
  computed,
  inject,
  input,
  output,
  signal,
  OnInit,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { LucideArrowLeftRight } from '@lucide/angular';
import { CuentaDto } from '@app/nucleo/api/model/cuentaDto';
import { TransferenciasService } from '@app/nucleo/api/api/transferencias.service';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { diaLima } from '@app/compartido/modelos/calendario';
import { campoFecha, campoNumero, fechaRegistro } from '@app/nucleo/utilidades/abastecimiento';
import { nombreEspacio, proyectar } from '@app/nucleo/utilidades/cuentas';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { Accion } from '@app/nucleo/utilidades/accion';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';

@Component({
  selector: 'g-formulario-transferencia',
  imports: [
    FormularioDinamicoComponent,
    AlertaComponent,
    ListaDetalleComponent,
    BotonComponent,
    ReactiveFormsModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './formulario-transferencia.component.html',
})
export class FormularioTransferenciaComponent implements OnInit {
  readonly cuentas = input.required<CuentaDto[]>();
  readonly recargar = output<void>();
  readonly icono = LucideArrowLeftRight;
  private readonly api = inject(TransferenciasService);
  private readonly modal = inject(ServicioModal);
  private readonly sugerida = inject(ActivatedRoute).snapshot.queryParamMap.get('origen');
  readonly accion = new Accion();
  readonly confirmando = signal(false);
  private readonly monto = campoNumero('monto', 'Monto (S/)', null, false, 0.01);
  private readonly definicion: Campo[] = [
    { clave: 'cuentaOrigenId', etiqueta: 'Cuenta de origen', tipo: 'selector', obligatorio: true },
    {
      clave: 'cuentaDestinoId',
      etiqueta: 'Cuenta de destino',
      tipo: 'selector',
      obligatorio: true,
      revalidarCon: 'cuentaOrigenId',
      validadores: [
        (c) =>
          c.value && c.value === c.parent?.get('cuentaOrigenId')?.value ? { mismaCuenta: true } : null,
      ],
    },
    {
      ...this.monto,
      revalidarCon: 'cuentaOrigenId',
      validadores: [
        ...(this.monto.validadores ?? []),
        (c) => {
          const id = c.parent?.get('cuentaOrigenId')?.value;
          const origen = id ? this.cuentas().find((x) => x.id === id) : null;
          return origen && Number(c.value) > origen.saldo ? { saldo: true } : null;
        },
      ],
    },
    {
      ...campoFecha(),
      ancho: 'mitad',
      validadores: [(c) => (c.value > diaLima(new Date()) ? { futura: true } : null)],
    },
    {
      clave: 'concepto',
      etiqueta: 'Concepto',
      ejemplo: 'Motivo de la transferencia',
      obligatorio: true,
      maximoCaracteres: 240,
    },
  ];
  readonly formulario = crearFormulario(this.definicion);
  private readonly valor = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.value,
  });
  readonly origen = computed(() => this.cuentas().find((c) => c.id === this.valor()['cuentaOrigenId']));
  readonly destino = computed(() =>
    this.cuentas().find((c) => c.id === this.valor()['cuentaDestinoId']),
  );
  readonly proyeccion = computed(() =>
    proyectar(this.origen(), this.destino(), Number(this.valor()['monto'])),
  );
  readonly campos = computed(() => {
    const lista = this.cuentas().map((c) => ({
      valor: c.id,
      etiqueta: c.nombre + ' · ' + nombreEspacio(c.espacio) + ' · ' + moneda(c.saldo),
    }));
    return this.definicion.map((c) =>
      c.clave === 'cuentaOrigenId'
        ? { ...c, opciones: lista }
        : c.clave === 'cuentaDestinoId'
          ? {
              ...c,
              opciones: lista.map((o) => ({ ...o, deshabilitada: o.valor === this.origen()?.id })),
            }
          : c,
    );
  });
  ngOnInit() {
    if (this.cuentas().some((c) => c.id === this.sugerida))
      this.formulario.patchValue({ cuentaOrigenId: this.sugerida });
  }
  async guardar() {
    if (this.confirmando() || this.accion.ocupada() || this.accion.conflicto()) return;
    this.formulario.markAllAsTouched();
    const o = this.origen(),
      d = this.destino(),
      p = this.proyeccion(),
      v = this.valor();
    if (this.formulario.invalid || !o || !d || !p?.valido) return;
    const monto = Number(v['monto']),
      concepto = String(v['concepto']).trim();
    this.confirmando.set(true);
    const aceptar = await this.modal.confirmar({
      titulo: p.nombre,
      texto:
        'Se transferirán ' +
        moneda(monto) +
        ' de «' +
        o.nombre +
        '» a «' +
        d.nombre +
        '» por ' +
        concepto +
        '.',
      confirmar: 'Confirmar transferencia',
      icono: this.icono,
    });
    this.confirmando.set(false);
    if (!aceptar) return;
    const crearTransferencia = {
      cuentaOrigenId: o.id,
      cuentaDestinoId: d.id,
      rowVersionOrigen: o.rowVersion,
      rowVersionDestino: d.rowVersion,
      monto,
      concepto,
      fecha: fechaRegistro(String(v['fecha'])),
    };
    this.accion.ejecutar(
      this.api.transferenciasCrear({ crearTransferencia }, 'body', false, {
        context: contextoFormulario(this.formulario),
      }),
      () => this.recargar.emit(),
      'Transferencia registrada por ' + moneda(monto),
    );
  }
}
