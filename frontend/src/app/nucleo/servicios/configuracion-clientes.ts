import { inject, Injectable, TemplateRef } from '@angular/core';
import { LucideUsers, LucideShoppingBag, LucideWallet, LucideClock } from '@lucide/angular';
import { ClientesService, ClientesListarRequestParams } from '../api/api/clientes.service';
import { ExportacionesService } from '../api/api/exportaciones.service';
import { ClienteDto } from '../api/model/clienteDto';
import { DatosCliente } from '../api/model/datosCliente';
import { EstadoRegistro } from '../api/model/estadoRegistro';
import { TipoCliente } from '../api/model/tipoCliente';
import { Mantenimiento } from '@app/compartido/modelos/mantenimiento';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { Celda } from '@app/compartido/modelos/columna-tabla';
import { Valores } from '@app/compartido/modelos/campo';
import { moneda } from '../utilidades/formatos';

const estados = Object.values(EstadoRegistro).map((valor) => ({ valor, etiqueta: valor }));
const tipos = Object.values(TipoCliente).map((valor) => ({ valor, etiqueta: valor }));
export function consultaClientes({
  page,
  pageSize,
  search,
  sortBy,
  sortDir,
  filtros,
}: ConsultaTabla): ClientesListarRequestParams {
  return {
    page,
    pageSize,
    search,
    sortBy,
    sortDir,
    estado: estados.find((e) => e.valor === filtros['estado'])?.valor,
    tipo: tipos.find((e) => e.valor === filtros['tipo'])?.valor,
  };
}
function datos(valores: Valores, original?: ClienteDto): DatosCliente {
  const texto = (clave: string) => String(valores[clave] ?? '').trim();
  return {
    nombre: texto('nombre'),
    correo: texto('correo') || null,
    distrito: texto('distrito') || null,
    telefono: texto('telefono') || null,
    tipo: valores['tipo'] === 'Empresa' ? 'Empresa' : 'Persona',
    estado: valores['estado'] === 'Inactivo' ? 'Inactivo' : 'Activo',
    rowVersion: original?.rowVersion,
  };
}
@Injectable({ providedIn: 'root' })
export class ConfiguracionClientes {
  private readonly api = inject(ClientesService);
  private readonly informes = inject(ExportacionesService);
  crear(plantilla?: TemplateRef<Celda<ClienteDto>>): Mantenimiento<ClienteDto> {
    return {
      titulo: 'Clientes',
      singular: 'cliente',
      clave: 'clientes',
      nombre: (c) => c.nombre,
      nuevo: 'Nuevo cliente',
      subtitulo: 'Información de contacto, compras y saldos pendientes.',
      buscar: 'Buscar por nombre, teléfono o correo…',
      tamano: 8,
      columnas: [
        { clave: 'nombre', titulo: 'Cliente', ordenable: true, tipo: 'plantilla', plantilla },
        { clave: 'tipo', titulo: 'Tipo', ordenable: true },
        { clave: 'distrito', titulo: 'Distrito', ordenable: true },
        { clave: 'numeroCompras', titulo: 'Compras', alineacion: 'centro' },
        { clave: 'totalComprado', titulo: 'Total comprado', tipo: 'moneda' },
        { clave: 'deuda', titulo: 'Deuda', tipo: 'moneda' },
        { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
      ],
      filtros: [
        { clave: 'tipo', titulo: 'Todos los tipos', opciones: tipos },
        { clave: 'estado', titulo: 'Todos los estados', opciones: estados },
      ],
      campos: [
        { clave: 'nombre', etiqueta: 'Nombre o razón social', obligatorio: true, maximoCaracteres: 240 },
        {
          clave: 'tipo',
          etiqueta: 'Tipo de cliente',
          tipo: 'selector',
          opciones: tipos,
          inicial: 'Persona',
          obligatorio: true,
          ancho: 'mitad',
        },
        {
          clave: 'estado',
          etiqueta: 'Estado',
          tipo: 'selector',
          opciones: estados.filter((e) => e.valor !== 'Archivado'),
          inicial: 'Activo',
          obligatorio: true,
          ancho: 'mitad',
        },
        {
          clave: 'telefono',
          etiqueta: 'Teléfono',
          tipo: 'telefono',
          maximoCaracteres: 30,
          ancho: 'mitad',
        },
        { clave: 'distrito', etiqueta: 'Distrito', maximoCaracteres: 240, ancho: 'mitad' },
        { clave: 'correo', etiqueta: 'Correo electrónico', tipo: 'correo', maximoCaracteres: 240 },
      ],
      listar: (q) => this.api.clientesListar(consultaClientes(q)),
      exportar: (q, formato) => {
        const parametros = consultaClientes(q);
        delete parametros.page;
        delete parametros.pageSize;
        return this.informes.exportacionesClientes({ ...parametros, formato }, 'response');
      },
      guardar: (valores, original, context) => {
        const datosCliente = datos(valores, original);
        return original
          ? this.api.clientesActualizar({ id: original.id, datosCliente }, 'body', false, { context })
          : this.api.clientesCrear({ datosCliente }, 'body', false, { context });
      },
      archivar: (c) => this.api.clientesArchivar({ id: c.id }),
      restaurar: (c) => this.api.clientesRestaurar({ id: c.id }),
      detalle: (c) => [
        { etiqueta: 'Tipo de cliente', valor: c.tipo },
        { etiqueta: 'Estado', valor: c.estado },
        { etiqueta: 'Teléfono', valor: c.telefono || '—' },
        { etiqueta: 'Correo', valor: c.correo || '—' },
        { etiqueta: 'Distrito', valor: c.distrito || '—' },
        { etiqueta: 'Compras', valor: c.numeroCompras },
        { etiqueta: 'Total comprado', valor: moneda(c.totalComprado) },
        { etiqueta: 'Deuda', valor: moneda(c.deuda) },
      ],
      indicadores: (p) => [
        { nombre: 'Clientes', valor: p.totalItems, icono: LucideUsers, detalle: 'Según los filtros' },
        {
          nombre: 'Compras',
          valor: p.items.reduce((s, c) => s + c.numeroCompras, 0),
          icono: LucideShoppingBag,
          detalle: 'En esta página',
        },
        {
          nombre: 'Total comprado',
          valor: moneda(p.items.reduce((s, c) => s + c.totalComprado, 0)),
          icono: LucideWallet,
          tono: 'ok',
          detalle: 'En esta página',
        },
        {
          nombre: 'Por cobrar',
          valor: moneda(p.items.reduce((s, c) => s + c.deuda, 0)),
          icono: LucideClock,
          tono: 'aviso',
          detalle: 'En esta página',
        },
      ],
    };
  }
}
