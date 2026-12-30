import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  signal,
  TemplateRef,
  viewChild,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { tap } from 'rxjs';
import {
  LucideBoxes,
  LucideWallet,
  LucidePackage,
  LucideArchive,
  LucideArchiveRestore,
  LucidePencil,
  LucideEye,
} from '@lucide/angular';
import { ProductosService } from '@app/nucleo/api/api/productos.service';
import { InventarioService } from '@app/nucleo/api/api/inventario.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { ProductoDto } from '@app/nucleo/api/model/productoDto';
import { ExistenciasDto } from '@app/nucleo/api/model/existenciasDto';
import { ServicioInventario } from '@app/nucleo/servicios/servicio-inventario';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { consultaProductos, filtroEstado, filtroStock } from '@app/nucleo/utilidades/inventario';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { FuenteTabla } from '../../modelos/pagina-resultado';
import { FiltroTabla } from '../../modelos/filtro-tabla';
import { Celda, ColumnaTabla } from '../../modelos/columna-tabla';
import { ExportarTabla } from '../../modelos/exportacion';
import { IndicadorVista } from '../../modelos/indicador';
import { TablaDatosComponent } from '@app/compartido/componentes/tabla-datos/tabla-datos.component';
import { IndicadoresComponent } from '@app/compartido/componentes/indicadores/indicadores.component';
import { TarjetaComponent } from '@app/compartido/componentes/tarjeta/tarjeta.component';
import { BotonIconoComponent } from '@app/compartido/componentes/boton-icono/boton-icono.component';
import { BarraProgresoComponent } from '@app/compartido/componentes/barra-progreso/barra-progreso.component';
import { MiniaturaProductoComponent } from '@app/compartido/componentes/miniatura-producto/miniatura-producto.component';
import { BotonComponent } from '@app/compartido/componentes/boton/boton.component';
import { AlertaComponent } from '@app/compartido/componentes/alerta/alerta.component';
@Component({
  selector: 'g-tabla-productos',
  imports: [
    RouterLink,
    TablaDatosComponent,
    IndicadoresComponent,
    TarjetaComponent,
    BotonIconoComponent,
    BarraProgresoComponent,
    MiniaturaProductoComponent,
    BotonComponent,
    AlertaComponent,
  ],
  templateUrl: './tabla-productos.component.html',
  styleUrl: './tabla-productos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TablaProductosComponent {
  readonly existencias = input(false);
  private readonly servicio = inject(ServicioInventario);
  private readonly productos = inject(ProductosService);
  private readonly inventario = inject(InventarioService);
  private readonly informes = inject(ExportacionesService);
  private readonly router = inject(Router);
  readonly iconos = {
    ver: LucideEye,
    editar: LucidePencil,
    archivar: LucideArchive,
    restaurar: LucideArchiveRestore,
  };
  readonly titulo = computed(() => (this.existencias() ? 'Existencias' : 'Productos'));
  readonly categorias = consultaReactiva(
    () => null,
    () => this.servicio.categorias(),
  );
  readonly filtros = computed<FiltroTabla[]>(() => [
    {
      clave: 'categoriaId',
      titulo: 'Todas las categorías',
      opciones: this.categorias.datos()?.map((c) => ({ valor: c.id, etiqueta: c.nombre })) ?? [],
    },
    filtroStock,
    filtroEstado,
  ]);
  private readonly tabla = viewChild<TablaDatosComponent<ProductoDto>>(TablaDatosComponent);
  private readonly nombre = viewChild<TemplateRef<Celda<ProductoDto>>>('nombre');
  private readonly nivel = viewChild<TemplateRef<Celda<ProductoDto>>>('nivel');
  readonly columnas = computed<ColumnaTabla<ProductoDto>[]>(() => {
    const nombre: ColumnaTabla<ProductoDto> = {
      clave: 'nombre',
      titulo: 'Producto',
      tipo: 'plantilla',
      plantilla: this.nombre(),
      ordenable: true,
    };
    const stock: ColumnaTabla<ProductoDto> = {
      clave: 'stock',
      titulo: 'Stock',
      alineacion: 'derecha',
      ordenable: true,
    };
    const situacion: ColumnaTabla<ProductoDto> = {
      clave: 'situacion',
      titulo: 'Situación',
      tipo: 'estado',
    };
    return this.existencias()
      ? [
          nombre,
          stock,
          { clave: 'stockMinimo', titulo: 'Mínimo', alineacion: 'derecha' },
          { clave: 'stockInicial', titulo: 'Nivel', tipo: 'plantilla', plantilla: this.nivel() },
          situacion,
          { clave: 'valorInventario', titulo: 'Valor total', tipo: 'moneda' },
        ]
      : [
          nombre,
          { clave: 'categoria', titulo: 'Categoría' },
          { clave: 'costo', titulo: 'Costo', tipo: 'moneda', ordenable: true },
          { clave: 'precio', titulo: 'Precio', tipo: 'moneda', ordenable: true },
          stock,
          situacion,
          { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
        ];
  });
  private readonly totales = signal<ExistenciasDto | null>(null);
  readonly indicadores = computed<IndicadorVista[]>(() => {
    const p = this.totales();
    if (!p || this.tabla()?.estado() !== 'datos') return [];
    return [
      { nombre: 'Productos', valor: p.totalItems, icono: LucidePackage, detalle: 'Según los filtros' },
      {
        nombre: 'Unidades totales',
        valor: p.unidadesTotales,
        icono: LucideBoxes,
        detalle: 'Todas las páginas',
      },
      {
        nombre: 'Valor del inventario',
        valor: moneda(p.valorTotal),
        icono: LucideWallet,
        tono: 'ok',
        detalle: 'Al costo de adquisición',
      },
    ];
  });
  readonly fuente: FuenteTabla<ProductoDto> = (q) =>
    this.existencias()
      ? this.inventario.inventarioExistencias(consultaProductos(q)).pipe(tap((p) => this.totales.set(p)))
      : this.productos.productosListar(consultaProductos(q));
  readonly exportar: ExportarTabla = (q, formato) => {
    const parametros = { ...consultaProductos(q, true), formato };
    return this.existencias()
      ? this.informes.exportacionesInventarioExistencias(parametros, 'response')
      : this.informes.exportacionesProductos(parametros, 'response');
  };
  readonly pendiente = signal(false);
  proporcion(p: ProductoDto) {
    return (100 * p.stock) / Math.max(1, p.stockMinimo * 2, p.stockInicial);
  }
  abrir(p: ProductoDto, editar = false) {
    if (p.estado === 'Archivado') {
      void this.cambiarEstado(p);
      return;
    }
    void this.router.navigate(['/negocio/productos', p.id, ...(editar ? ['editar'] : [])]);
  }
  async cambiarEstado(p: ProductoDto) {
    if (this.pendiente()) return;
    this.pendiente.set(true);
    try {
      if (await this.servicio.cambiarEstado(p)) this.tabla()?.recargar();
    } finally {
      this.pendiente.set(false);
    }
  }
}
