import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { EstadoConsultaComponent } from '@app/compartido/componentes/estado-consulta/estado-consulta.component';
import { PaginaMantenimientoComponent } from '@app/compartido/componentes/pagina-mantenimiento/pagina-mantenimiento.component';
import { Campo } from '@app/compartido/modelos/campo';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import { ExportacionesService } from '@app/nucleo/api/api/exportaciones.service';
import { DatosMateriaPrima } from '@app/nucleo/api/model/datosMateriaPrima';
import { MateriaPrimaDto } from '@app/nucleo/api/model/materiaPrimaDto';
import { UnidadMedida } from '@app/nucleo/api/model/unidadMedida';
import { ServicioAbastecimiento } from '@app/nucleo/servicios/servicio-abastecimiento';
import {
  campoEstado,
  campoNumero,
  cantidadConUnidad,
  consultaMaterias,
  estadoEditable,
  filtroProveedor,
  unidades,
  valorEnum,
} from '@app/nucleo/utilidades/abastecimiento';
import { importeValido } from '@app/nucleo/utilidades/comercio';
import { consultaReactiva } from '@app/nucleo/utilidades/consulta';
import { filtroEstado } from '@app/nucleo/utilidades/inventario';
import { entero } from '@app/nucleo/utilidades/validadores';

@Component({
  selector: 'g-materias-primas',
  imports: [PaginaMantenimientoComponent, EstadoConsultaComponent],
  templateUrl: './materias-primas.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MateriasPrimasComponent {
  private readonly servicio = inject(ServicioAbastecimiento);
  private readonly api = this.servicio.materias;
  private readonly informes = inject(ExportacionesService);
  readonly proveedores = consultaReactiva(
    () => null,
    () => this.servicio.inventario.proveedores(false),
  );
  readonly config = computed<Mantenimiento<MateriaPrimaDto>>(() => {
    const proveedores = this.proveedores.datos() ?? [];
    const cantidad = (clave: string, etiqueta: string): Campo => ({
      ...campoNumero(clave, etiqueta),
      revalidarCon: 'unidad',
      validadores: [importeValido, (c) => (c.parent?.get('unidad')?.value === 'und' ? entero(c) : null)],
    });
    return {
      clave: 'materias-primas',
      titulo: 'Materias primas',
      singular: 'materia prima',
      nuevo: 'Nueva materia prima',
      editar: 'Editar materia prima',
      tamano: 8,
      subtitulo: 'Controla el costo y las existencias de los insumos de producción.',
      buscar: 'Buscar por nombre…',
      nombre: (m) => m.nombre,
      filtros: [
        filtroProveedor(proveedores),
        { clave: 'unidad', titulo: 'Todas las unidades', opciones: unidades },
        {
          clave: 'bajoMinimo',
          titulo: 'Todas las existencias',
          opciones: [
            { valor: 'si', etiqueta: 'En el mínimo o por debajo' },
            { valor: 'no', etiqueta: 'Sobre el mínimo' },
          ],
        },
        filtroEstado,
      ],
      columnas: [
        { clave: 'nombre', titulo: 'Materia prima', ordenable: true },
        { clave: 'proveedor', titulo: 'Proveedor' },
        { clave: 'costo', titulo: 'Costo unitario', tipo: 'moneda', ordenable: true },
        {
          clave: 'stock',
          titulo: 'Stock',
          ordenable: true,
          texto: (m) => cantidadConUnidad(m.stock, m.unidad),
        },
        {
          clave: 'stockMinimo',
          titulo: 'Mínimo',
          ordenable: true,
          texto: (m) => cantidadConUnidad(m.stockMinimo, m.unidad),
        },
        {
          clave: 'unidad',
          titulo: 'Existencias',
          tipo: 'estado',
          texto: (m) => (m.stock === 0 ? 'Agotado' : m.stock <= m.stockMinimo ? 'StockBajo' : 'Normal'),
        },
        { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
      ],
      campos: [
        { clave: 'nombre', etiqueta: 'Nombre', obligatorio: true, maximoCaracteres: 240 },
        {
          clave: 'unidad',
          etiqueta: 'Unidad',
          tipo: 'selector',
          opciones: unidades,
          inicial: 'und',
          obligatorio: true,
          ancho: 'mitad',
        },
        campoNumero('costo', 'Costo unitario (S/)'),
        cantidad('stock', 'Stock actual'),
        cantidad('stockMinimo', 'Stock mínimo'),
        {
          clave: 'proveedorId',
          etiqueta: 'Proveedor',
          tipo: 'selector',
          ejemplo: 'Sin proveedor',
          opciones: filtroProveedor(proveedores.filter((p) => p.estado === 'Activo')).opciones,
        },
        campoEstado,
      ],
      listar: (q) => this.api.materiasPrimasListar(consultaMaterias(q)),
      exportar: (q, formato) =>
        this.informes.exportacionesMateriasPrimas({ ...consultaMaterias(q, true), formato }, 'response'),
      guardar: (v, m, context) => {
        const datosMateriaPrima: DatosMateriaPrima = {
          nombre: String(v['nombre']).trim(),
          unidad: valorEnum(UnidadMedida, v['unidad']),
          costo: Number(v['costo']),
          stock: Number(v['stock']),
          stockMinimo: Number(v['stockMinimo']),
          proveedorId: String(v['proveedorId'] ?? '') || null,
          estado: estadoEditable(v['estado']),
          rowVersion: m?.rowVersion,
        };
        return m
          ? this.api.materiasPrimasActualizar({ id: m.id, datosMateriaPrima }, 'body', false, {
              context,
            })
          : this.api.materiasPrimasCrear({ datosMateriaPrima }, 'body', false, { context });
      },
      archivar: (m) => this.api.materiasPrimasArchivar({ id: m.id }),
      restaurar: (m) => this.api.materiasPrimasRestaurar({ id: m.id }),
    };
  });
}
