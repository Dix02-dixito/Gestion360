import { forkJoin } from 'rxjs';
import { CuentasService } from '../api/api/cuentas.service';
import { CategoriasPersonalesService } from '../api/api/categoriasPersonales.service';
import type { IngresoPersonalDto } from '../api/model/ingresoPersonalDto';
import type { GastoPersonalDto } from '../api/model/gastoPersonalDto';
import type { ColumnaTabla } from '@app/compartido/modelos/columna-tabla';
import { consultaReactiva, todasLasPaginas } from './consulta';
import { inject, linkedSignal } from '@angular/core';
import { mesActual, MesCalendario, diaLima } from '@app/compartido/modelos/calendario';
import { EstadoPeriodo } from '../estado/estado-periodo';
import { ConsultaTabla } from '@app/compartido/modelos/pagina-resultado';
import { Campo, Valores } from '@app/compartido/modelos/campo';
import { Frecuencia } from '../api/model/frecuencia';
import { TipoPersonal } from '../api/model/tipoPersonal';
import { TipoCategoriaPersonal } from '../api/model/tipoCategoriaPersonal';
import { CategoriaPersonalDto } from '../api/model/categoriaPersonalDto';
import { CuentaDto } from '../api/model/cuentaDto';
import { MesFinanzasDto } from '../api/model/mesFinanzasDto';
import { TotalCategoriaDto } from '../api/model/totalCategoriaDto';
import { ConfiguracionGrafico } from './graficos';
import { opciones, consultaPeriodo, fechas } from './comercio';
import { consultaPorEstado, filtroEstado, etiquetaPeriodo } from './inventario';
import {
  campoFecha,
  campoEstado,
  campoNumero,
  estadoEditable,
  fechaRegistro,
  valorEnum,
} from './abastecimiento';
import { moneda } from './formatos';
export function moverMes(m: MesCalendario, salto: number) {
  const fecha = new Date(Date.UTC(m.anio, m.mes - 1 + salto, 1));
  return { anio: fecha.getUTCFullYear(), mes: fecha.getUTCMonth() + 1 };
}
export function mesPersonal() {
  const periodo = inject(EstadoPeriodo);
  return linkedSignal(() =>
    moverMes(mesActual(), periodo.seleccionado().id === 'mes-anterior' ? -1 : 0),
  );
}
export function limites(m: MesCalendario) {
  const inicio = new Date(Date.UTC(m.anio, m.mes - 1, 1)),
    fin = new Date(Date.UTC(m.anio, m.mes, 0));
  return { desde: inicio.toISOString().slice(0, 10), hasta: fin.toISOString().slice(0, 10) };
}
export const fechaLocal = (fecha: string) => diaLima(new Date(fecha));
export const fechaDatos = (valor: unknown, original?: string) =>
  original && fechaLocal(original) === valor ? original : fechaRegistro(String(valor));
export const nombreFrecuencia = (v: Frecuencia) =>
  ({ Mensual: 'Mensual', Quincenal: 'Quincenal', Unica: 'Única', PorProyecto: 'Por proyecto' })[v];
export const frecuencia: Campo = {
  clave: 'frecuencia',
  etiqueta: 'Frecuencia',
  tipo: 'selector',
  obligatorio: true,
  opciones: opciones(Frecuencia, nombreFrecuencia),
  inicial: 'Unica',
  ancho: 'mitad',
};
export const categoriaCampo = (categorias: CategoriaPersonalDto[], obligatorio: boolean): Campo => ({
  clave: 'categoriaId',
  etiqueta: 'Categoría',
  tipo: 'selector',
  obligatorio,
  opciones: categorias.map((c) => ({
    valor: c.id,
    etiqueta: c.nombre,
    deshabilitada: c.estado !== 'Activo',
  })),
});
export function consultaPersonal(q: ConsultaTabla, completa = false) {
  return {
    ...consultaPorEstado(q, completa),
    ...consultaPeriodo(q, completa),
    cuentaId: q.filtros['cuentaId'],
    categoriaId: q.filtros['categoriaId'],
    tipo: valorEnum(TipoPersonal, q.filtros['tipo']),
    frecuencia: valorEnum(Frecuencia, q.filtros['frecuencia']),
  };
}
export function catalogosPersonales(tipo: TipoCategoriaPersonal) {
  const cuentas = inject(CuentasService);
  const categorias = inject(CategoriasPersonalesService);
  return consultaReactiva(
    () => tipo,
    (tipo) =>
      forkJoin({
        cuentas: todasLasPaginas((page) =>
          cuentas.cuentasListar({ espacio: 'Personal', page, pageSize: 100 }),
        ),
        categorias: todasLasPaginas((page) =>
          categorias.categoriasPersonalesListar({ tipo, page, pageSize: 100 }),
        ),
      }),
  );
}
export function preparacion(
  tipo: TipoCategoriaPersonal,
  cuentas: CuentaDto[],
  categorias: CategoriaPersonalDto[],
) {
  const ingreso = tipo === 'Ingreso',
    dia = ingreso ? 'diaCobro' : 'diaPago';
  const campos: Campo[] = [
    {
      clave: ingreso ? 'nombre' : 'descripcion',
      etiqueta: ingreso ? 'Nombre' : 'Descripción',
      obligatorio: true,
      maximoCaracteres: 240,
    },
    {
      clave: 'tipo',
      etiqueta: 'Tipo',
      tipo: 'selector',
      opciones: opciones(TipoPersonal),
      obligatorio: true,
      inicial: 'Variable',
      ancho: 'mitad',
    },
    campoNumero('monto', 'Monto (S/)', null, false, 0.01),
    categoriaCampo(categorias, !ingreso),
    {
      clave: 'cuentaId',
      etiqueta: 'Cuenta personal',
      tipo: 'selector',
      obligatorio: true,
      opciones: cuentas.map((c) => ({
        valor: c.id,
        etiqueta: c.nombre + ' · ' + moneda(c.saldo),
        deshabilitada: c.estado !== 'Activo',
      })),
    },
    { ...campoFecha(), ancho: 'mitad' },
    frecuencia,
    {
      ...campoNumero(dia, ingreso ? 'Día de cobro' : 'Día de pago', null, true, 1),
      obligatorio: false,
      max: 31,
    },
    { ...campoEstado, ancho: 'mitad' },
  ];
  const filtros = [
    {
      clave: 'cuentaId',
      titulo: 'Todas las cuentas',
      opciones: cuentas.map((c) => ({ valor: c.id, etiqueta: c.nombre })),
    },
    {
      clave: 'categoriaId',
      titulo: 'Todas las categorías',
      opciones: categorias.map((c) => ({ valor: c.id, etiqueta: c.nombre })),
    },
    { clave: 'tipo', titulo: 'Todos los tipos', opciones: opciones(TipoPersonal) },
    { clave: 'frecuencia', titulo: 'Todas las frecuencias', opciones: frecuencia.opciones },
    filtroEstado,
    ...fechas,
  ];
  const columnas = [
    { clave: 'fecha', titulo: 'Fecha', tipo: 'fecha', ordenable: true },
    { clave: 'tipo', titulo: 'Tipo', ordenable: true },
    {
      clave: 'categoriaId',
      titulo: 'Categoría',
      texto: (x) => categorias.find((c) => c.id === x.categoriaId)?.nombre ?? '—',
    },
    {
      clave: 'cuentaId',
      titulo: 'Cuenta',
      texto: (x) => cuentas.find((c) => c.id === x.cuentaId)?.nombre ?? '—',
    },
    { clave: 'frecuencia', titulo: 'Frecuencia', texto: (x) => nombreFrecuencia(x.frecuencia) },
    { clave: 'monto', titulo: 'Monto', tipo: 'moneda', ordenable: true },
    { clave: 'estado', titulo: 'Estado', tipo: 'estado' },
  ] satisfies ColumnaTabla<IngresoPersonalDto | GastoPersonalDto>[];
  return { campos, filtros, columnas };
}
export function datosPersonales(v: Valores, anterior?: { fecha: string; rowVersion: string }) {
  return {
    tipo: valorEnum(TipoPersonal, v['tipo']),
    monto: Number(v['monto']),
    cuentaId: String(v['cuentaId']),
    fecha: fechaDatos(v['fecha'], anterior?.fecha),
    frecuencia: valorEnum(Frecuencia, v['frecuencia']),
    estado: estadoEditable(v['estado']),
    rowVersion: anterior?.rowVersion,
  };
}
export function comparacion(meses: MesFinanzasDto[]): ConfiguracionGrafico {
  return {
    tipo: 'combinado',
    etiquetas: meses.map((m) => etiquetaPeriodo(m.mes)),
    series: [
      { nombre: 'Ingresos', tipo: 'barras', valores: meses.map((m) => m.ingresos) },
      { nombre: 'Gastos', tipo: 'barras', valores: meses.map((m) => m.gastos) },
      { nombre: 'Ahorro', tipo: 'linea', valores: meses.map((m) => m.ahorro) },
    ],
  };
}
export function distribucion(grupos: TotalCategoriaDto[]): ConfiguracionGrafico {
  return {
    tipo: 'dona',
    etiquetas: grupos.map((g) => g.nombre),
    series: [{ nombre: 'Gastos', valores: grupos.map((g) => g.monto) }],
  };
}
