import { Component, ChangeDetectionStrategy, inject, computed, signal, DestroyRef } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { LucideWallet } from '@lucide/angular';
import { EMPTY, expand, reduce, Observable, firstValueFrom } from 'rxjs';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { CuentasService } from '@app/nucleo/api/api/cuentas.service';
import { CuentaDto } from '@app/nucleo/api/model/cuentaDto';
import { MetodoPago } from '@app/nucleo/api/model/metodoPago';
import { CobrosService } from '@app/nucleo/api/api/cobros.service';
import { PagosProveedorService } from '@app/nucleo/api/api/pagosProveedor.service';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { contextoFormulario, mensajeError } from '@app/nucleo/autenticacion/interceptor-errores';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Operacion, ResultadoOperacion } from '../../modelos/operacion';
import { BotonComponent } from '../boton/boton.component';
import { ModalComponent } from '../modal/modal.component';
import { CampoFormularioComponent } from '../campo-formulario/campo-formulario.component';
@Component({
  selector: 'g-modal-operacion',
  templateUrl: './modal-operacion.component.html',
  styleUrl: './modal-operacion.component.scss',
  imports: [ModalComponent, BotonComponent, CampoFormularioComponent, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModalOperacionComponent {
  readonly capa = inyectarCapa<Operacion, ResultadoOperacion>();
  private readonly destruir = inject(DestroyRef);
  private readonly cuentasApi = inject(CuentasService);
  private readonly cobros = inject(CobrosService);
  private readonly pagos = inject(PagosProveedorService);
  private readonly avisos = inject(ServicioNotificacionesToast);
  private readonly operacion = this.capa.datos;
  readonly cobro = this.operacion.tipo === 'cobro';
  readonly titulo = this.cobro ? 'Registrar cobro' : 'Registrar pago';
  readonly referencia =
    this.operacion.tipo === 'cobro'
      ? this.operacion.deuda.numero + ' · ' + this.operacion.deuda.cliente
      : this.operacion.deuda.comprobante + ' · ' + this.operacion.deuda.proveedor;
  readonly saldo =
    this.operacion.tipo === 'cobro' ? this.operacion.deuda.saldo : this.operacion.deuda.saldoPendiente;
  readonly icono = LucideWallet;
  readonly metodos = Object.values(MetodoPago);
  readonly cuentas = signal<CuentaDto[]>([]);
  readonly estado = signal<'cargando' | 'listo' | 'error'>('cargando');
  readonly error = signal('');
  readonly dinero = moneda;
  readonly formulario = inject(NonNullableFormBuilder).group({
    monto: [
      this.saldo,
      [
        Validators.required,
        Validators.min(0.01),
        Validators.max(this.saldo),
        Validators.pattern(/^\d+(\.\d{1,2})?$/),
      ],
    ],
    cuentaId: ['', Validators.required],
    metodo: inject(NonNullableFormBuilder).control<MetodoPago>('Efectivo'),
  });
  readonly campos = this.formulario.controls;
  private readonly valor = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.value,
  });
  readonly restante = computed(() => moneda(Math.max(0, this.saldo - (this.valor().monto ?? 0))));
  readonly insuficiente = computed(() => {
    const cuenta = this.cuentas().find((c) => c.id === this.valor().cuentaId);
    return !this.cobro && !!cuenta && cuenta.saldo < (this.valor().monto ?? 0);
  });
  constructor() {
    this.cargar();
  }
  cargar() {
    const pagina = (page: number) =>
      this.cuentasApi.cuentasListar({ page, pageSize: 100, espacio: 'Negocio', estado: 'Activo' });
    this.estado.set('cargando');
    pagina(1)
      .pipe(
        expand((p) => (p.page < p.totalPages ? pagina(p.page + 1) : EMPTY)),
        reduce((lista, p) => lista.concat(p.items), [] as CuentaDto[]),
        takeUntilDestroyed(this.destruir),
      )
      .subscribe({
        next: (lista) => {
          this.cuentas.set(lista);
          this.estado.set('listo');
        },
        error: () => this.estado.set('error'),
      });
  }
  async guardar() {
    this.formulario.markAllAsTouched();
    if (
      this.formulario.invalid ||
      this.insuficiente() ||
      this.capa.ocupada() ||
      this.estado() !== 'listo'
    )
      return;
    const op = this.operacion;
    const { monto, cuentaId, metodo } = this.formulario.getRawValue();
    const rowVersion = op.deuda.rowVersion;
    const opciones = { context: contextoFormulario(this.formulario) };
    const llamada: Observable<ResultadoOperacion> =
      op.tipo === 'cobro'
        ? this.cobros.cobrosRegistrar(
            {
              registrarCobro: {
                monto,
                cuentaId,
                metodo,
                rowVersion,
                documento: op.deuda.documento,
                documentoId: op.deuda.documentoId,
              },
            },
            'body',
            false,
            opciones,
          )
        : this.pagos.pagosProveedorRegistrar(
            { pagarProveedor: { monto, cuentaId, rowVersion, cuentaPorPagarId: op.deuda.id } },
            'body',
            false,
            opciones,
          );
    this.capa.ocupada.set(true);
    this.error.set('');
    try {
      const resultado = await firstValueFrom(llamada.pipe(takeUntilDestroyed(this.destruir)));
      this.avisos.mostrar(
        (this.cobro ? 'Cobro' : 'Pago') + ' registrado por ' + moneda(resultado.monto) + '.',
      );
      this.capa.cerrar(resultado);
    } catch (e) {
      this.error.set(mensajeError(e));
    } finally {
      this.capa.ocupada.set(false);
    }
  }
}
