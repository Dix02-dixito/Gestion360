import { computed, signal } from '@angular/core';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { Campo } from '@app/compartido/modelos/campo';
import { FiltroTabla } from '@app/compartido/modelos/filtro-tabla';

import { diaLima } from '@app/compartido/modelos/calendario';
import { CondicionCompra } from '../api/model/condicionCompra';
import { EstadoCompra } from '../api/model/estadoCompra';
import { EstadoLote } from '../api/model/estadoLote';
import { EstadoPorPagar } from '../api/model/estadoPorPagar';
import { ProductoDto } from '../api/model/productoDto';
import { MateriaPrimaDto } from '../api/model/materiaPrimaDto';
import { ProveedorDto } from '../api/model/proveedorDto';
import { TipoLineaCompra } from '../api/model/tipoLineaCompra';
import { ItemCompra } from '../api/model/itemCompra';
import { UnidadMedida } from '../api/model/unidadMedida';
import { consultaPorEstado, estadosEditables } from './inventario';
import { calcularVenta, centimos, consultaPeriodo, importeValido, opciones } from './comercio';
import { entero } from './validadores';

export function valorEnum<T extends string>(valores: Record<string, T>, valor: unknown) {
  return Object.values(valores).find((v) => v === valor);
}
export const estadoEditable = (valor: unknown): 'Activo' | 'Inactivo' =>
  valor === 'Inactivo' ? 'Inactivo' : 'Activo';
export const campoEstado: Campo = {
  clave: 'estado',
  etiqueta: 'Estado',
  tipo: 'selector',
  inicial: 'Activo',
  obligatorio: true,
  opciones: estadosEditables,
};
export const campoFecha = (): Campo => ({
  clave: 'fecha',
  etiqueta: 'Fecha',
  tipo: 'fecha',
  inicial: diaLima(new Date()),
  obligatorio: true,
});
export const fechaRegistro = (dia: string) => dia + 'T00:00:00-05:00';
export const campoNumero = (
  clave: string,
  etiqueta: string,
  inicial: number | null = 0,
  esEntero = false,
  min = 0,
): Campo => ({
  clave,
  etiqueta,
  tipo: 'numero',
  obligatorio: true,
  min,
  inicial,
  ancho: 'mitad',
  paso: esEntero ? 1 : 0.01,
  max: esEntero ? 2147483647 : undefined,
  validadores: [esEntero ? entero : importeValido],
});
export const condicionTexto = (c: CondicionCompra) =>
  ({ Contado: 'Contado', Credito15: 'Crédito a 15 días', Credito30: 'Crédito a 30 días' })[c];
export const condiciones = opciones(CondicionCompra, condicionTexto);
export const unidades = opciones(UnidadMedida);
export const cantidadConUnidad = (n: number, u: UnidadMedida) =>
  n.toLocaleString('es-PE', { maximumFractionDigits: 2 }) + ' ' + u;
export const filtroProveedor = (proveedores: readonly ProveedorDto[]): FiltroTabla => ({
  clave: 'proveedorId',
  titulo: 'Todos los proveedores',
  opciones: proveedores.map((p) => ({ valor: p.id, etiqueta: p.razonSocial })),
});
export function consultaCompras(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPeriodo(q, completa),
    proveedorId: q.filtros['proveedorId'],
    condicion: valorEnum(CondicionCompra, q.filtros['condicion']),
    estado: valorEnum(EstadoCompra, q.filtros['estado']),
  };
}
export function consultaPagos(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPeriodo(q, completa),
    proveedorId: q.filtros['proveedorId'],
    estado: valorEnum(EstadoPorPagar, q.filtros['estado']),
  };
}
export function consultaMaterias(q: ConsultaTabla, completa = false) {
  const nivel = q.filtros['bajoMinimo'];
  return {
    ...consultaPorEstado(q, completa),
    proveedorId: q.filtros['proveedorId'],
    unidad: valorEnum(UnidadMedida, q.filtros['unidad']),
    bajoMinimo: nivel ? nivel === 'si' : undefined,
  };
}
export function consultaRecetas(q: ConsultaTabla, completa = false) {
  return { ...consultaPorEstado(q, completa), productoId: q.filtros['productoId'] };
}
export function consultaLotes(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPeriodo(q, completa),
    productoId: q.filtros['productoId'],
    recetaId: q.filtros['recetaId'],
    estado: valorEnum(EstadoLote, q.filtros['estado']),
  };
}
export function resumenCompra(total: number) {
  return calcularVenta(total, 0, true);
}

export interface ArticuloCosto {
  id: string;
  tipo: TipoLineaCompra;
  nombre: string;
  unidad: UnidadMedida;
  costo: number;
  stock: number;
}
export function convertirArticulos(
  materias: MateriaPrimaDto[],
  productos: ProductoDto[] = [],
): ArticuloCosto[] {
  return [
    ...productos.map((p): ArticuloCosto => ({
      id: p.id,
      tipo: 'Producto',
      nombre: p.nombre,
      unidad: 'und',
      costo: p.costo,
      stock: p.stock,
    })),
    ...materias.map((m): ArticuloCosto => ({
      id: m.id,
      tipo: 'MateriaPrima',
      nombre: m.nombre,
      unidad: m.unidad,
      costo: m.costo,
      stock: m.stock,
    })),
  ];
}
export interface LineaCosto {
  articulo: ArticuloCosto;
  cantidad: number;
  costo: number;
  importe: number;
}
export function validarCantidad(valor: number, unidad: UnidadMedida) {
  return (
    Number.isSafeInteger(centimos(valor)) &&
    valor > 0 &&
    centimos(valor) / 100 === valor &&
    (unidad !== 'und' || (Number.isInteger(valor) && valor <= 2147483647))
  );
}
export class LineasCosto {
  constructor(readonly receta = false) {}
  private readonly lista = signal<LineaCosto[]>([]);
  readonly lineas = this.lista.asReadonly();
  readonly pendiente = signal(false);
  readonly total = computed(() => this.lista().reduce((s, l) => s + centimos(l.importe), 0) / 100);
  readonly valida = computed(() => this.lista().length > 0 && !this.pendiente());
  readonly items = computed<ItemCompra[]>(() =>
    this.lista().map((l) => ({
      tipo: l.articulo.tipo,
      cantidad: l.cantidad,
      costoUnitario: l.costo,
      ...(l.articulo.tipo === 'Producto'
        ? { productoId: l.articulo.id }
        : { materiaPrimaId: l.articulo.id }),
    })),
  );
  readonly insumos = computed(() =>
    this.lista().map((l) => ({ materiaPrimaId: l.articulo.id, cantidad: l.cantidad })),
  );
  guardar(articulo: ArticuloCosto, cantidad: number, costo: number, editar?: string) {
    if (!validarCantidad(cantidad, articulo.unidad))
      return articulo.unidad === 'und'
        ? 'Indica una cantidad entera positiva.'
        : 'Ingresa una cantidad positiva con hasta dos decimales.';
    if (this.receta) {
      if (articulo.tipo !== 'MateriaPrima') return 'Selecciona una materia prima.';
      costo = articulo.costo;
    }
    if (costo < 0 || (!this.receta && costo === 0) || centimos(costo) / 100 !== costo)
      return 'Revisa el costo unitario.';
    const producto = centimos(cantidad) * centimos(costo);
    if (!Number.isSafeInteger(producto)) return 'El importe es demasiado grande.';
    const importe = Math.round(producto / 100) / 100;
    if (!this.receta && !importe) return 'La línea debe sumar al menos un céntimo.';
    if (!editar && this.lista().length >= 200) return 'El máximo es de 200 líneas.';
    if (this.lista().some((l) => l.articulo.id === articulo.id && l.articulo.id !== editar))
      return 'Este artículo ya está en la lista. Edita la cantidad en la línea existente.';
    const linea = { articulo, cantidad, costo, importe };
    this.lista.update((actuales) =>
      editar ? actuales.map((l) => (l.articulo.id === editar ? linea : l)) : [...actuales, linea],
    );
    return '';
  }
  quitar(id: string) {
    this.lista.update((ls) => ls.filter((l) => l.articulo.id !== id));
  }
}
