import {
  Component,
  ChangeDetectionStrategy,
  inject,
  computed,
  TemplateRef,
  viewChild,
} from '@angular/core';
import { LucideTags, LucideLayers, LucidePackage, LucideWallet } from '@lucide/angular';
import { CategoriasService } from '@app/nucleo/api/api/categorias.service';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { CategoriaDto } from '@app/nucleo/api/model/categoriaDto';
import { DatosCategoria } from '@app/nucleo/api/model/datosCategoria';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import { Celda } from '@app/compartido/modelos/columna-tabla';
import { consultaPorEstado, estadosEditables, filtroEstado } from '@app/nucleo/utilidades/inventario';
import { moneda } from '@app/nucleo/utilidades/formatos';
import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
@Component({
  selector: 'g-categorias-productos',
  imports: [PaginaMantenimientoComponent],
  templateUrl: './categorias-productos.component.html',
  styleUrl: './categorias-productos.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoriasProductosComponent {
  private readonly api = inject(CategoriasService);
  private readonly informes = inject(ExportacionesService);
  private readonly nombre = viewChild<TemplateRef<Celda<CategoriaDto>>>('nombre');
  readonly configuracion = computed<Mantenimiento<CategoriaDto>>(() => ({
    titulo: 'Categorías de productos',
    singular: 'categoría',
    clave: 'categorias-productos',
    nombre: (c) => c.nombre,
    nuevo: 'Nueva categoría',
    subtitulo: 'Organiza el catálogo y consulta las ventas del mes por categoría.',
    buscar: 'Buscar por nombre…',
    tamano: 8,
    columnas: [
      {
        clave: 'nombre',
        titulo: 'Categoría',
        ordenable: true,
        tipo: 'plantilla',
        plantilla: this.nombre(),
      },
      { clave: 'descripcion', titulo: 'Descripción' },
      { clave: 'productos', titulo: 'Productos', alineacion: 'derecha' },
      { clave: 'ventasMes', titulo: 'Ventas del mes', tipo: 'moneda' },
      { clave: 'estado', titulo: 'Estado', tipo: 'estado', ordenable: true },
    ],
    filtros: [filtroEstado],
    campos: [
      { clave: 'nombre', etiqueta: 'Nombre', obligatorio: true, maximoCaracteres: 240 },
      { clave: 'descripcion', etiqueta: 'Descripción', tipo: 'area', maximoCaracteres: 240 },
      { clave: 'color', etiqueta: 'Color', tipo: 'color', inicial: '#006d5f', ancho: 'mitad' },
      {
        clave: 'estado',
        etiqueta: 'Estado',
        tipo: 'selector',
        opciones: estadosEditables,
        inicial: 'Activo',
        obligatorio: true,
        ancho: 'mitad',
      },
    ],
    listar: (q) => this.api.categoriasListar(consultaPorEstado(q)),
    exportar: (q, formato) =>
      this.informes.exportacionesCategorias({ ...consultaPorEstado(q, true), formato }, 'response'),
    guardar: (valores, original, context) => {
      const datosCategoria: DatosCategoria = {
        nombre: String(valores['nombre']).trim(),
        descripcion: String(valores['descripcion'] ?? '').trim() || null,
        color: String(valores['color'] || '#006d5f'),
        estado: valores['estado'] === 'Inactivo' ? 'Inactivo' : 'Activo',
        rowVersion: original?.rowVersion,
      };
      return original
        ? this.api.categoriasActualizar({ id: original.id, datosCategoria }, 'body', false, { context })
        : this.api.categoriasCrear({ datosCategoria }, 'body', false, { context });
    },
    archivar: (c) => this.api.categoriasArchivar({ id: c.id }),
    restaurar: (c) => this.api.categoriasRestaurar({ id: c.id }),
    detalle: (c) => [
      { etiqueta: 'Descripción', valor: c.descripcion || '—' },
      { etiqueta: 'Estado', valor: c.estado },
      { etiqueta: 'Color', valor: c.color || '—' },
      { etiqueta: 'Productos', valor: c.productos },
      { etiqueta: 'Ventas del mes', valor: moneda(c.ventasMes) },
    ],
    indicadores: (p) => [
      { nombre: 'Categorías', valor: p.totalItems, icono: LucideTags, detalle: 'Según los filtros' },
      {
        nombre: 'Activas',
        valor: p.items.filter((c) => c.estado === 'Activo').length,
        icono: LucideLayers,
        detalle: 'En esta página',
        tono: 'ok',
      },
      {
        nombre: 'Productos',
        valor: p.items.reduce((n, c) => n + c.productos, 0),
        icono: LucidePackage,
        detalle: 'En esta página',
      },
      {
        nombre: 'Ventas del mes',
        valor: moneda(p.items.reduce((n, c) => n + c.ventasMes, 0)),
        icono: LucideWallet,
        detalle: 'En esta página',
        tono: 'ok',
      },
    ],
  }));
}
