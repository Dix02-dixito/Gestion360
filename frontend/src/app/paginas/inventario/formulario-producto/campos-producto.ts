import { ValidatorFn } from '@angular/forms';
import { Campo, Valores } from '@app/compartido/modelos/campo';
import { CategoriaDto } from '@app/nucleo/api/model/categoriaDto';
import { ProveedorDto } from '@app/nucleo/api/model/proveedorDto';
import { ProductoDto } from '@app/nucleo/api/model/productoDto';
import { DatosProducto } from '@app/nucleo/api/model/datosProducto';
import { estadosEditables } from '@app/nucleo/utilidades/inventario';
import { entero } from '@app/nucleo/utilidades/validadores';

const soles: ValidatorFn = (c) =>
  c.value == null || (typeof c.value === 'number' && Number(c.value.toFixed(2)) === c.value)
    ? null
    : { decimales: true };
export function identidad(categorias: CategoriaDto[], proveedores: ProveedorDto[]): Campo[] {
  return [
    {
      clave: 'nombre',
      etiqueta: 'Nombre del producto',
      obligatorio: true,
      maximoCaracteres: 240,
      ejemplo: 'Ej. Mouse ATK Phantom',
    },
    {
      clave: 'sku',
      etiqueta: 'SKU',
      obligatorio: true,
      maximoCaracteres: 64,
      ancho: 'mitad',
      ejemplo: 'Ej. ATK-PH-01',
    },
    {
      clave: 'categoriaId',
      etiqueta: 'Categoría',
      tipo: 'selector',
      obligatorio: true,
      ancho: 'mitad',
      opciones: categorias.map((c) => ({ valor: c.id, etiqueta: c.nombre })),
    },
    {
      clave: 'proveedorId',
      etiqueta: 'Proveedor',
      tipo: 'selector',
      ejemplo: 'Sin proveedor',
      ancho: 'mitad',
      opciones: proveedores.map((p) => ({ valor: p.id, etiqueta: p.razonSocial })),
    },
    {
      clave: 'ubicacion',
      etiqueta: 'Ubicación',
      ejemplo: 'Ej. Estante A-2',
      maximoCaracteres: 240,
      ancho: 'mitad',
    },
    { clave: 'descripcion', etiqueta: 'Descripción', tipo: 'area', maximoCaracteres: 2000 },
  ];
}
const cantidad = {
  tipo: 'numero',
  ancho: 'mitad',
  obligatorio: true,
  min: 0,
  max: 2147483647,
  paso: 1,
} as const;
export const precios: Campo[] = [
  {
    clave: 'costo',
    etiqueta: 'Costo unitario (S/)',
    tipo: 'numero',
    obligatorio: true,
    min: 0,
    ancho: 'mitad',
    validadores: [soles],
    ejemplo: '0.00',
  },
  {
    clave: 'precio',
    etiqueta: 'Precio de venta (S/)',
    tipo: 'numero',
    obligatorio: true,
    min: 0.01,
    ancho: 'mitad',
    validadores: [
      soles,
      (c) =>
        c.value == null ||
        c.parent?.get('costo')?.value == null ||
        c.value > c.parent.get('costo')?.value
          ? null
          : { precio: true },
    ],
    ejemplo: '0.00',
  },
];
export function existencias(editar: boolean): Campo[] {
  return [
    {
      ...cantidad,
      validadores: [entero],
      clave: 'stockInicial',
      etiqueta: 'Stock inicial',
      inicial: 0,
      deshabilitado: editar,
      ayuda: editar ? 'Para cambiar el stock, registra un ajuste.' : '',
    },
    {
      ...cantidad,
      validadores: [entero],
      clave: 'stockMinimo',
      etiqueta: 'Stock mínimo',
      inicial: 0,
      ayuda: 'Se alertará al alcanzar este nivel.',
    },
    {
      clave: 'estado',
      etiqueta: 'Estado',
      tipo: 'selector',
      opciones: estadosEditables,
      obligatorio: true,
      inicial: 'Activo',
    },
  ];
}
export function datosProducto(valores: Valores, original?: ProductoDto): DatosProducto {
  const texto = (clave: string) => String(valores[clave] ?? '').trim();
  return {
    nombre: texto('nombre'),
    sku: texto('sku').toUpperCase(),
    categoriaId: texto('categoriaId'),
    proveedorId: texto('proveedorId') || null,
    ubicacion: texto('ubicacion') || null,
    descripcion: texto('descripcion') || null,
    costo: Number(valores['costo']),
    precio: Number(valores['precio']),
    stockMinimo: Number(valores['stockMinimo']),
    ...(!original
      ? { stockInicial: Number(valores['stockInicial']) }
      : { rowVersion: original.rowVersion }),
    estado: valores['estado'] === 'Inactivo' ? 'Inactivo' : 'Activo',
  };
}
