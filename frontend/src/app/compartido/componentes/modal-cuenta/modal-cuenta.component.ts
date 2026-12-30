import { Component, ChangeDetectionStrategy, inject, DestroyRef } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { LucideWallet } from '@lucide/angular';
import { CuentasService } from '@app/nucleo/api/api/cuentas.service';
import { CuentaDto } from '@app/nucleo/api/model/cuentaDto';
import { TipoCuenta } from '@app/nucleo/api/model/tipoCuenta';
import { Espacio } from '@app/nucleo/api/model/espacio';
import { inyectarCapa } from '@app/nucleo/servicios/servicio-capas';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { Campo, crearFormulario } from '../../modelos/campo';
import { ModalComponent } from '@app/compartido/componentes/modal/modal.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
export const tipos: Record<TipoCuenta, string> = {
  Efectivo: 'Efectivo',
  CuentaCorriente: 'Cuenta corriente',
  Sueldo: 'Sueldo',
  Ahorros: 'Ahorros',
  BilleteraDigital: 'Billetera digital',
  TarjetaCredito: 'Tarjeta de crédito',
};
export const nombreTipoCuenta = (cuenta: CuentaDto) => tipos[cuenta.tipo];
export const espacios = [
  { valor: 'Negocio', etiqueta: 'Mi negocio' },
  { valor: 'Personal', etiqueta: 'Mi día a día' },
] as const;

@Component({
  selector: 'g-modal-cuenta',
  templateUrl: './modal-cuenta.component.html',
  imports: [ModalComponent, FormularioDinamicoComponent, BotonComponent, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ModalCuentaComponent {
  readonly capa = inyectarCapa<{ espacio: Espacio; cuenta?: CuentaDto }, CuentaDto>();
  private readonly api = inject(CuentasService);
  private readonly destruir = inject(DestroyRef);
  readonly cuenta = this.capa.datos.cuenta;
  readonly icono = LucideWallet;
  readonly campos: Campo[] = [
    {
      clave: 'nombre',
      etiqueta: 'Nombre de la cuenta',
      obligatorio: true,
      maximoCaracteres: 240,
      ejemplo: 'Ej. Caja tienda',
    },
    {
      clave: 'espacio',
      etiqueta: 'Espacio',
      tipo: 'selector',
      obligatorio: true,
      opciones: espacios,
      inicial: this.capa.datos.espacio,
      deshabilitado: !!this.cuenta,
      ancho: 'mitad',
    },
    {
      clave: 'tipo',
      etiqueta: 'Tipo de cuenta',
      tipo: 'selector',
      obligatorio: true,
      opciones: Object.values(TipoCuenta).map((valor) => ({ valor, etiqueta: tipos[valor] })),
      inicial: 'Efectivo',
      ancho: 'mitad',
    },
    { clave: 'banco', etiqueta: 'Banco', maximoCaracteres: 240, ancho: 'mitad' },
    { clave: 'referencia', etiqueta: 'Referencia', maximoCaracteres: 240, ancho: 'mitad' },
    {
      clave: 'saldoInicial',
      etiqueta: 'Saldo inicial (S/)',
      tipo: 'numero',
      obligatorio: true,
      min: 0,
      inicial: 0,
      deshabilitado: !!this.cuenta,
      validadores: [Validators.pattern(/^\d+(\.\d{1,2})?$/)],
    },
  ];
  readonly formulario = crearFormulario(this.campos, this.cuenta ? { ...this.cuenta } : {});
  guardar() {
    this.formulario.markAllAsTouched();
    if (this.formulario.invalid || this.capa.ocupada()) return;
    const datos = this.formulario.getRawValue();
    const datosCuenta = {
      nombre: String(datos['nombre']).trim(),
      tipo: Object.values(TipoCuenta).find((t) => t === datos['tipo']),
      espacio: espacios.find((e) => e.valor === datos['espacio'])?.valor,
      banco: String(datos['banco'] ?? '').trim() || null,
      referencia: String(datos['referencia'] ?? '').trim() || null,
      saldoInicial: Number(datos['saldoInicial']),
      rowVersion: this.cuenta?.rowVersion,
      estado: this.cuenta?.estado ?? 'Activo',
    };
    const opciones = { context: contextoFormulario(this.formulario) };
    const peticion = this.cuenta
      ? this.api.cuentasActualizar({ id: this.cuenta.id, datosCuenta }, 'body', false, opciones)
      : this.api.cuentasCrear({ datosCuenta }, 'body', false, opciones);
    this.capa.ocupada.set(true);
    peticion
      .pipe(
        takeUntilDestroyed(this.destruir),
        finalize(() => this.capa.ocupada.set(false)),
      )
      .subscribe({
        next: (cuenta) => this.capa.cerrar(cuenta),
        error: () => this.formulario.markAllAsTouched(),
      });
  }
}
