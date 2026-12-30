import { ChangeDetectionStrategy, Component, inject, computed, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, switchMap } from 'rxjs';
import {
  LucideDynamicIcon,
  LucidePencil,
  LucideArchive,
  LucideBoxes,
  LucideShoppingCart,
  LucideTrendingUp,
  LucideWallet,
} from '@lucide/angular';
import { ProductosService } from '@app/nucleo/api/api/productos.service';
import { ProveedoresService } from '@app/nucleo/api/api/proveedores.service';
import { ProductoDto } from '@app/nucleo/api/model/productoDto';
import { FichaProductoDto } from '@app/nucleo/api/model/fichaProductoDto';
import { EstadoPeriodo } from '@app/nucleo/estado/estado-periodo';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { moneda, porcentaje } from '@app/nucleo/utilidades/formatos';
import { etiquetaPeriodo, rentabilidad } from '@app/nucleo/utilidades/inventario';
import { ConfiguracionGrafico } from '@app/nucleo/utilidades/graficos';
import { IndicadorVista } from '@app/compartido/modelos/indicador';
import { GaleriaProductoComponent } from '../galeria-producto/galeria-producto.component';
import { EncabezadoPaginaComponent } from '@app/compartido/componentes/encabezado-pagina/encabezado-pagina.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { TablaMovimientosComponent } from '@app/compartido/componentes/tabla-movimientos/tabla-movimientos.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { ListaDetalleComponent } from '@app/compartido/componentes/lista-detalle/lista-detalle.component';
import { GraficoComponent } from '@app/compartido/componentes/grafico/grafico.component';
import { InsigniaEstadoComponent } from '@app/compartido/componentes/insignia-estado/insignia-estado.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
import { ControlSegmentadoComponent } from '@app/compartido/componentes/control-segmentado/control-segmentado.component';
@Component({
  selector: 'g-detalle-producto',
  imports: [
    RouterLink,
    LucideDynamicIcon,
    EncabezadoPaginaComponent,
    TarjetaComponent,
    TablaMovimientosComponent,
    IndicadoresComponent,
    BotonComponent,
    EstadoConsultaComponent,
    ListaDetalleComponent,
    GraficoComponent,
    InsigniaEstadoComponent,
    AlertaComponent,
    ControlSegmentadoComponent,
    GaleriaProductoComponent,
  ],
  templateUrl: './detalle-producto.component.html',
  styleUrl: './detalle-producto.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DetalleProductoComponent {
  private readonly id = toSignal(inject(ActivatedRoute).paramMap.pipe(map((m) => m.get('id')!)), {
    requireSync: true,
  });
  private readonly router = inject(Router);
  private readonly api = inject(ProductosService);
  private readonly proveedores = inject(ProveedoresService);
  private readonly servicio = inject(ServicioInventario);
  readonly periodo = inject(EstadoPeriodo).seleccionado;
  readonly iconos = { editar: LucidePencil, archivar: LucideArchive };
  readonly archivando = signal(false);
  readonly unidad = signal('ventas');
  readonly opciones = [
    { valor: 'ventas', etiqueta: 'Soles' },
    { valor: 'unidades', etiqueta: 'Unidades' },
  ];
  readonly consulta = consultaReactiva(
    () => ({ id: this.id(), periodo: this.periodo().id, pageSize: 8 }),
    (q) =>
      this.api.productosObtener(q).pipe(
        switchMap((f) => {
          const p = f.producto;
          const nombre = p.proveedorId
            ? this.proveedores.proveedoresObtener({ id: p.proveedorId }).pipe(
                map((x) => x.razonSocial),
                catchError(() => of('No disponible')),
              )
            : of('Sin proveedor');
          return nombre.pipe(
            map((proveedor) => ({
              producto: p,
              indicadores: this.indicadores(f),
              ventas: f.ventasSeisMeses,
              movimientos: f.movimientos,
              informacion: [
                { etiqueta: 'SKU', valor: p.sku },
                { etiqueta: 'Categoría', valor: p.categoria },
                { etiqueta: 'Proveedor', valor: proveedor },
                { etiqueta: 'Ubicación', valor: p.ubicacion || '—' },
                { etiqueta: 'Costo unitario', valor: moneda(p.costo) },
                { etiqueta: 'Precio de venta', valor: moneda(p.precio) },
                { etiqueta: 'Stock inicial', valor: p.stockInicial },
                { etiqueta: 'Stock mínimo', valor: p.stockMinimo },
                { etiqueta: 'Descripción', valor: p.descripcion || '—' },
              ],
            })),
          );
        }),
      ),
  );
  readonly grafico = computed<ConfiguracionGrafico>(() => {
    const datos = this.consulta.datos()?.ventas ?? [];
    const soles = this.unidad() === 'ventas';
    return {
      tipo: 'linea',
      unidad: soles ? 'soles' : 'numero',
      etiquetas: datos.map((v) => etiquetaPeriodo(v.mes)),
      series: [
        {
          nombre: soles ? 'Ventas' : 'Unidades',
          valores: datos.map((v) => (soles ? v.ventas : v.unidades)),
          relleno: true,
        },
      ],
    };
  });
  private indicadores(f: FichaProductoDto): IndicadorVista[] {
    const p = f.producto;
    return [
      {
        nombre: 'Stock actual',
        valor: p.stock,
        icono: LucideBoxes,
        tono: p.situacion === 'Normal' ? 'acento' : p.stock ? 'aviso' : 'peligro',
        detalle: 'Mínimo de ' + p.stockMinimo + ' unidades',
      },
      {
        nombre: 'Vendidos en 30 días',
        valor: f.vendidos30Dias,
        icono: LucideShoppingCart,
        detalle: 'Unidades vendidas',
      },
      {
        nombre: 'Margen unitario',
        valor: moneda(f.margenUnitario),
        icono: LucideTrendingUp,
        tono: 'ok',
        detalle: porcentaje(rentabilidad(p.costo, p.precio).margen) + ' del precio',
      },
      {
        nombre: 'Valor en inventario',
        valor: moneda(f.valorInventario),
        icono: LucideWallet,
        detalle: 'Al costo actual',
      },
    ];
  }
  async archivar(p: ProductoDto) {
    if (this.archivando()) return;
    this.archivando.set(true);
    try {
      if (await this.servicio.cambiarEstado(p)) await this.router.navigate(['/negocio/productos']);
    } finally {
      this.archivando.set(false);
    }
  }
}
