import { ChangeDetectionStrategy, Component, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { LucideSave } from '@lucide/angular';
import { forkJoin } from 'rxjs';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EditorCostosComponent } from '@app/compartido/componentes/editor-costos/editor-costos.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { ResumenImportesComponent } from '@app/compartido/componentes/resumen-importes/resumen-importes.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { ComprasService } from '@app/nucleo/api/api/compras.service';
import { CondicionCompra } from '@app/nucleo/api/model/condicionCompra';
import { CrearCompra } from '@app/nucleo/api/model/crearCompra';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { ServicioAbastecimiento } from '@app/nucleo/servicios/servicio-abastecimiento';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import {
  LineasCosto,
  campoFecha,
  condiciones,
  fechaRegistro,
  filtroProveedor,
  resumenCompra,
  valorEnum,
} from '@app/nucleo/utilidades/abastecimiento';
import { Accion } from '@app/nucleo/utilidades/accion';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { fechaCorta, moneda } from '@app/nucleo/utilidades/formatos';

@Component({
  selector: 'g-formulario-compra',
  imports: [
    EncabezadoPaginaComponent,
    AlertaComponent,
    TarjetaComponent,
    FormularioDinamicoComponent,
    EditorCostosComponent,
    ResumenImportesComponent,
    BotonComponent,
    EstadoConsultaComponent,
    RouterLink,
    ReactiveFormsModule,
  ],
  templateUrl: './formulario-compra.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormularioCompraComponent {
  private readonly servicio = inject(ServicioAbastecimiento);
  private readonly comercio = inject(ServicioComercio);
  private readonly api = inject(ComprasService);
  private readonly router = inject(Router);
  readonly icono = LucideSave;
  readonly accion = new Accion();
  readonly lineas = new LineasCosto();
  readonly consulta = consultaReactiva(
    () => null,
    () =>
      forkJoin({
        proveedores: this.servicio.inventario.proveedores(),
        catalogo: this.servicio.catalogo(),
        cuentas: this.comercio.cuentas(),
      }),
  );
  private readonly datos: Campo[] = [
    { clave: 'proveedorId', etiqueta: 'Proveedor', tipo: 'selector', obligatorio: true },
    {
      clave: 'comprobante',
      etiqueta: 'Comprobante',
      obligatorio: true,
      ejemplo: 'F001-000123',
      maximoCaracteres: 200,
      ancho: 'mitad',
    },
    { ...campoFecha(), ancho: 'mitad' },
  ];
  private readonly condicion: Campo = {
    clave: 'condicion',
    etiqueta: 'Condición de pago',
    obligatorio: true,
    tipo: 'selector',
    opciones: condiciones,
    inicial: 'Contado',
  };
  private readonly cuenta: Campo = {
    clave: 'cuentaId',
    etiqueta: 'Cuenta de origen',
    tipo: 'selector',
    obligatorio: true,
  };
  readonly formulario = crearFormulario([...this.datos, this.condicion, this.cuenta]);
  private readonly valores = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.getRawValue(),
  });
  readonly campos = computed(() =>
    this.datos.map((c) =>
      c.clave === 'proveedorId'
        ? { ...c, opciones: filtroProveedor(this.consulta.datos()?.proveedores ?? []).opciones }
        : c,
    ),
  );
  readonly forma = computed(() => valorEnum(CondicionCompra, this.valores()['condicion']));
  readonly contado = computed(() => this.forma() === 'Contado');
  readonly pago = computed<Campo[]>(() =>
    this.contado()
      ? [
          this.condicion,
          {
            ...this.cuenta,
            opciones: this.consulta
              .datos()
              ?.cuentas.map((c) => ({ valor: c.id, etiqueta: c.nombre + ' · ' + moneda(c.saldo) })),
          },
        ]
      : [this.condicion],
  );
  readonly resumen = computed(() => resumenCompra(this.lineas.total()));
  readonly insuficiente = computed(() => {
    const cuenta = this.consulta.datos()?.cuentas.find((c) => c.id === this.valores()['cuentaId']);
    return this.contado() && !!cuenta && cuenta.saldo < this.lineas.total();
  });
  readonly vence = computed(() => {
    const fecha = this.valores()['fecha'];
    if (!fecha || this.contado() || !this.forma()) return '';
    const inicio = Date.parse(fechaRegistro(String(fecha)));
    if (!Number.isFinite(inicio)) return '';
    return fechaCorta(
      new Date(inicio + (this.forma() === 'Credito15' ? 15 : 30) * 86400000).toISOString(),
    );
  });
  constructor() {
    effect(() => {
      const control = this.formulario.controls['cuentaId'];
      if (this.contado()) control.enable({ emitEvent: false });
      else control.disable({ emitEvent: false });
    });
  }
  guardar() {
    this.formulario.markAllAsTouched();
    const f = this.formulario.getRawValue(),
      condicion = this.forma();
    if (
      !condicion ||
      this.formulario.invalid ||
      !this.lineas.valida() ||
      this.insuficiente() ||
      this.accion.ocupada()
    )
      return;
    const crearCompra: CrearCompra = {
      proveedorId: String(f['proveedorId']),
      comprobante: String(f['comprobante']).trim(),
      fecha: fechaRegistro(String(f['fecha'])),
      condicion,
      cuentaId: this.contado() ? String(f['cuentaId']) : null,
      items: this.lineas.items(),
    };
    this.accion.ejecutar(
      this.api.comprasCrear({ crearCompra }, 'body', false, {
        context: contextoFormulario(this.formulario),
      }),
      () => void this.router.navigate(['/negocio/compras']),
      'Compra ' + crearCompra.comprobante + ' registrada por ' + moneda(this.lineas.total()) + '.',
    );
  }
}
