import { Component, ChangeDetectionStrategy, inject, computed, signal } from '@angular/core';

import { RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { forkJoin } from 'rxjs';
import {
  LucideDynamicIcon,
  LucidePlus,
  LucideWallet,
  LucideHistory,
  LucideDownload,
} from '@lucide/angular';
import { PosService } from '@app/nucleo/api/api/pos.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { VentaDto } from '@app/nucleo/api/model/ventaDto';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';
import { ServicioComercio } from '@app/nucleo/servicios/servicio-comercio';
import { ServicioExportacion } from '@app/nucleo/servicios/servicio-exportacion';
import { ServicioModal } from '@app/nucleo/servicios/servicio-modal';
import { ServicioNotificacionesToast } from '@app/nucleo/servicios/servicio-notificaciones-toast';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { calcularVenta, importeValido } from '@app/nucleo/utilidades/comercio';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { Accion } from '@app/nucleo/utilidades/accion';
import { Carrito } from '@app/compartido/modelos/carrito';
import { Campo, crearFormulario } from '@app/compartido/modelos/campo';
import {
  ModalVentaComponent,
  CobroVenta,
} from '@app/compartido/componentes/modal-venta/modal-venta.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { BarraFiltrosComponent } from '@app/compartido/componentes/barra-filtros/barra-filtros.component';
import { EstadoVacioComponent } from '@app/compartido/componentes/estado-vacio/estado-vacio.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { PaginacionComponent } from '@app/compartido/componentes/paginacion/paginacion.component';
import { MiniaturaProductoComponent } from '@app/compartido/componentes/miniatura-producto/miniatura-producto.component';
import { EditorLineasComponent } from '@app/compartido/componentes/editor-lineas/editor-lineas.component';
import { ResumenImportesComponent } from '@app/compartido/componentes/resumen-importes/resumen-importes.component';
import { FormularioDinamicoComponent } from '@app/compartido/componentes/formulario-dinamico/formulario-dinamico.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
@Component({
  selector: 'g-punto-venta',
  imports: [
    LucideDynamicIcon,
    RouterLink,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    BotonComponent,
    BarraFiltrosComponent,
    EstadoVacioComponent,
    EstadoConsultaComponent,
    PaginacionComponent,
    MiniaturaProductoComponent,
    EditorLineasComponent,
    ResumenImportesComponent,
    FormularioDinamicoComponent,
    AlertaComponent,
  ],
  templateUrl: './punto-venta.component.html',
  styleUrl: './punto-venta.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PuntoVentaComponent {
  private readonly api = inject(PosService);
  private readonly inventario = inject(ServicioInventario);
  private readonly servicio = inject(ServicioComercio);
  private readonly modal = inject(ServicioModal);
  private readonly toast = inject(ServicioNotificacionesToast);
  private readonly exportacion = inject(ServicioExportacion);
  private readonly informes = inject(ExportacionesService);
  private readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly iconos = {
    agregar: LucidePlus,
    pagar: LucideWallet,
    historial: LucideHistory,
    descargar: LucideDownload,
  };
  readonly carrito = new Carrito();
  readonly dinero = moneda;
  readonly recibo = new Accion();
  readonly ultima = signal<VentaDto | null>(null);
  readonly pagina = signal(1);
  readonly busqueda = signal('');
  readonly categoria = signal('');
  readonly filtros = computed(() => ({ categoriaId: this.categoria() }));
  readonly datos = consultaReactiva(
    () => null,
    () =>
      forkJoin({
        negocio: this.servicio.negocio.negocioObtener(),
        clientes: this.servicio.clientes(),
        categorias: this.inventario.categorias(true),
      }),
  );
  readonly categorias = computed(() => [
    {
      clave: 'categoriaId',
      titulo: 'Todas las categorías',
      opciones: this.datos.datos()?.categorias.map((c) => ({ etiqueta: c.nombre, valor: c.id })) ?? [],
    },
  ]);
  readonly parametros = computed(() => ({
    search: this.busqueda() || undefined,
    categoriaId: this.categoria() || undefined,
  }));
  readonly productos = consultaReactiva(
    () => ({ filtros: this.parametros(), page: this.pagina(), periodo: this.periodo().id }),
    ({ filtros, page }) => this.api.posProductos({ ...filtros, page, pageSize: 12 }),
  );
  private readonly cliente: Campo = {
    clave: 'clienteId',
    tipo: 'selector',
    etiqueta: 'Cliente',
    ejemplo: 'Cliente mostrador',
  };
  private readonly descuento: Campo = {
    clave: 'descuento',
    tipo: 'numero',
    etiqueta: 'Descuento (S/)',
    min: 0,
    inicial: 0,
    validadores: [importeValido],
  };
  readonly formulario = crearFormulario([this.cliente, this.descuento]);
  private readonly valores = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.getRawValue(),
  });
  readonly campos = computed<Campo[]>(() => [
    { ...this.cliente, opciones: this.datos.datos()?.clientes },
    this.descuento,
  ]);
  readonly totales = computed(() =>
    calcularVenta(
      this.carrito.subtotal(),
      Number(this.valores()['descuento'] ?? 0),
      this.datos.datos()?.negocio.preciosConIgv ?? true,
    ),
  );
  filtrar(busqueda: string, categoria: string) {
    this.busqueda.set(busqueda);
    this.categoria.set(categoria);
    this.pagina.set(1);
  }
  async vaciar() {
    if (
      await this.modal.confirmar({
        titulo: 'Vaciar carrito',
        texto: 'Se quitarán todos los productos de esta venta.',
        confirmar: 'Vaciar',
        peligro: true,
      })
    )
      this.limpiar();
  }
  private limpiar() {
    this.carrito.vaciar();
    this.formulario.reset({ clienteId: '', descuento: 0 });
  }
  async cobrar() {
    const total = this.totales(),
      datos = this.datos.datos();
    if (!datos || !total.valido || !this.carrito.unidades() || this.formulario.invalid) return;
    const cliente = datos.clientes.find((c) => c.valor === this.valores()['clienteId']);
    const peticion: CobroVenta = {
      borrador: {
        items: this.carrito.items(),
        clienteId: cliente?.valor ?? null,
        descuento: total.descuento,
      },
      total: total.total,
      cliente: cliente?.etiqueta ?? 'Cliente mostrador',
      credito: datos.negocio.ventasAlCredito,
    };
    const venta = await this.modal.abrir(ModalVentaComponent, peticion);
    if (!venta) return;
    this.ultima.set(venta);
    this.limpiar();
    this.pagina.set(1);
    this.productos.recargar();
    this.toast.mostrar('Venta ' + venta.numero + ' registrada por ' + moneda(venta.total) + '.');
  }
  descargar(venta: VentaDto) {
    this.servicio.comprobante(this.recibo, venta);
  }
  exportar() {
    const filtros = this.parametros();
    void this.exportacion.abrir({
      titulo: 'Productos disponibles',
      descargar: (formato) =>
        this.informes.exportacionesPosProductos({ ...filtros, formato }, 'response'),
    });
  }
}
