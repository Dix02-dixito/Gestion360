import { Component, ChangeDetectionStrategy, inject, computed, effect } from '@angular/core';

import { Router, RouterLink, ActivatedRoute } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule, FormControl } from '@angular/forms';
import { LucidePlus, LucideSave } from '@lucide/angular';
import { forkJoin, map, tap, of } from 'rxjs';
import { PedidosService } from '@app/nucleo/api/api/pedidos.service';
import { DatosPedido } from '@app/nucleo/api/model/datosPedido';
import { MetodoPago } from '@app/nucleo/api/model/metodoPago';
import { CanalPedido } from '@app/nucleo/api/model/canalPedido';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { contextoFormulario } from '@app/nucleo/autenticacion/interceptor-errores';
import { Accion } from '@app/nucleo/utilidades/accion';
import {
  calcularVenta,
  canales,
  campoMetodo,
  importeValido,
  centimos,
} from '@app/nucleo/utilidades/comercio';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { diaLima } from '@app/compartido/modelos/calendario';
import { Carrito } from '@app/compartido/modelos/carrito';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EditorLineasComponent } from '@app/compartido/componentes/editor-lineas/editor-lineas.component';
import { ResumenImportesComponent } from '@app/compartido/componentes/resumen-importes/resumen-importes.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';

function horaLima(fecha: string) {
  const d = new Date(fecha);
  return (
    diaLima(d) +
    'T' +
    d.toLocaleTimeString('es-PE', {
      timeZone: 'America/Lima',
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
    })
  );
}

@Component({
  selector: 'g-formulario-pedido',
  imports: [
    RouterLink,
    ReactiveFormsModule,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    FormularioDinamicoComponent,
    BotonComponent,
    EditorLineasComponent,
    ResumenImportesComponent,
    AlertaComponent,
    EstadoConsultaComponent,
  ],
  templateUrl: './formulario-pedido.component.html',
  styleUrl: './formulario-pedido.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormularioPedidoComponent {
  private readonly api = inject(PedidosService);
  private readonly servicio = inject(ServicioComercio);
  private readonly inventario = inject(ServicioInventario);
  private readonly router = inject(Router);
  readonly id = toSignal(inject(ActivatedRoute).paramMap.pipe(map((p) => p.get('id'))), {
    requireSync: true,
  });
  readonly carrito = new Carrito(false);
  readonly seleccion = new FormControl('', { nonNullable: true });
  readonly accion = new Accion();
  readonly iconos = { agregar: LucidePlus, guardar: LucideSave };
  readonly dinero = moneda;
  private readonly datos: Campo[] = [
    { clave: 'clienteId', etiqueta: 'Cliente', tipo: 'selector', obligatorio: true },
    {
      clave: 'canal',
      etiqueta: 'Canal',
      tipo: 'selector',
      opciones: canales,
      obligatorio: true,
      ancho: 'mitad',
    },
    {
      clave: 'fechaEntrega',
      etiqueta: 'Fecha y hora de entrega',
      tipo: 'fecha-hora',
      obligatorio: true,
      ancho: 'mitad',
      ayuda: 'Hora de Lima',
      validadores: [
        (c) =>
          c.value && String(c.value).slice(0, 10) < diaLima(new Date())
            ? { servidor: 'La fecha de entrega no puede ser anterior a hoy.' }
            : null,
      ],
    },
    {
      clave: 'notas',
      etiqueta: 'Notas',
      tipo: 'area',
      maximoCaracteres: 240,
      ejemplo: 'Indicaciones para preparar o entregar el pedido…',
    },
  ];
  private readonly anticipo: Campo = {
    clave: 'anticipo',
    etiqueta: 'Anticipo (S/)',
    tipo: 'numero',
    min: 0,
    validadores: [importeValido],
    deshabilitado: !!this.id(),
    ayuda: this.id() ? 'Registra los pagos adicionales desde el detalle.' : '',
  };
  readonly formulario = crearFormulario([
    ...this.datos,
    this.anticipo,
    campoMetodo,
    { clave: 'cuentaId', etiqueta: 'Cuenta', obligatorio: true },
  ]);
  private readonly valores = toSignal(this.formulario.valueChanges);
  readonly consulta = consultaReactiva(this.id, (id) =>
    forkJoin({
      clientes: this.servicio.clientes(),
      productos: this.inventario.productos(true),
      cuenta: this.servicio.campoCuenta(),
      negocio: this.servicio.negocio.negocioObtener(),
      original: id ? this.api.pedidosObtener({ id }) : of(null),
    }).pipe(
      tap(({ original: p, productos }) => {
        this.carrito.vaciar();
        this.accion.limpiar();
        for (const linea of p?.items ?? []) {
          const producto = productos.find((pr) => pr.id === linea.productoId);
          if (producto) this.carrito.agregar(producto, linea.cantidad);
        }
        this.formulario.reset({
          clienteId: p?.clienteId ?? '',
          canal: p?.canal ?? 'WhatsApp',
          fechaEntrega: p
            ? horaLima(p.fechaEntrega)
            : diaLima(new Date(Date.now() + 86400000)) + 'T12:00',
          anticipo: p?.anticipo ?? 0,
          notas: p?.notas ?? '',
          metodo: 'Efectivo',
          cuentaId: '',
        });
        const cliente = this.formulario.controls['clienteId'];
        if (p && p.total > p.saldoPendiente) cliente.disable();
        else cliente.enable();
      }),
      map((d) => ({
        ...d,
        campos: this.datos.map((c) => (c.clave === 'clienteId' ? { ...c, opciones: d.clientes } : c)),
        faltante: d.original?.items.some((l) => !d.productos.some((p) => p.id === l.productoId)),
        pagado: d.original ? centimos(d.original.total) - centimos(d.original.saldoPendiente) : 0,
        incluido: d.original
          ? centimos(d.original.total) ===
            d.original.items.reduce((s, l) => s + centimos(l.precioUnitario) * l.cantidad, 0)
          : d.negocio.preciosConIgv,
      })),
    ),
  );
  readonly total = computed(() =>
    calcularVenta(this.carrito.subtotal(), 0, this.consulta.datos()?.incluido ?? true),
  );
  readonly abono = computed(() => Number(this.valores()?.['anticipo'] ?? 0));
  readonly saldo = computed(() => {
    const d = this.consulta.datos();
    return (centimos(this.total().total) - (d?.original ? d.pagado : centimos(this.abono()))) / 100;
  });
  readonly pago = computed(() => {
    const d = this.consulta.datos();
    return d && !d.original && this.abono() > 0
      ? [this.anticipo, campoMetodo, d.cuenta]
      : [this.anticipo];
  });
  constructor() {
    effect(() => {
      const cobrar = !this.id() && this.abono() > 0;
      for (const clave of ['cuentaId', 'metodo']) {
        const control = this.formulario.controls[clave];
        if (cobrar) control.enable({ emitEvent: false });
        else control.disable({ emitEvent: false });
      }
    });
  }
  agregar() {
    const p = this.consulta.datos()?.productos.find((x) => x.id === this.seleccion.value);
    if (p) {
      this.carrito.agregar(p);
      this.seleccion.reset();
    }
  }
  guardar() {
    const d = this.consulta.datos(),
      f = this.formulario.getRawValue();
    this.formulario.markAllAsTouched();
    const canal = Object.values(CanalPedido).find((x) => x === f['canal']);
    if (
      !d ||
      !canal ||
      this.accion.ocupada() ||
      this.accion.conflicto() ||
      this.saldo() < 0 ||
      this.formulario.invalid ||
      !this.carrito.unidades() ||
      d.faltante
    )
      return;
    const original = d.original;
    const cobrar = !original && this.abono() > 0;
    const datosPedido: DatosPedido = {
      items: this.carrito.items(),
      clienteId: String(f['clienteId']),
      canal,
      fechaEntrega: String(f['fechaEntrega']).slice(0, 16) + ':00-05:00',
      anticipo: original?.anticipo ?? this.abono(),
      notas: String(f['notas'] ?? '').trim() || null,
      rowVersion: original?.rowVersion,
      cuentaId: cobrar ? String(f['cuentaId']) : null,
      metodo: cobrar ? Object.values(MetodoPago).find((m) => m === f['metodo']) : null,
    };
    const opciones = { context: contextoFormulario(this.formulario) };
    this.accion.ejecutar(
      original
        ? this.api.pedidosActualizar({ id: original.id, datosPedido }, 'body', false, opciones)
        : this.api.pedidosCrear({ datosPedido }, 'body', false, opciones),
      (p) => void this.router.navigate(['/negocio/pedidos', p.id]),
      original ? 'Pedido actualizado.' : 'Pedido registrado.',
    );
  }
}
