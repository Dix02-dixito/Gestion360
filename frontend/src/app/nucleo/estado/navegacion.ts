import {
  LucideIcon,
  LucideLayoutDashboard,
  LucidePackage,
  LucideShoppingCart,
  LucideShoppingBag,
  LucideFactory,
  LucideChartPie,
  LucideWallet,
  LucideBell,
  LucideUserRound,
  LucideSettings,
  LucideLayoutGrid,
  LucideArrowDownLeft,
  LucideArrowUpRight,
  LucideTags,
  LucideArrowLeftRight,
  LucideCalendarDays,
  LucideChartNoAxesCombined,
  LucidePiggyBank,
  LucideCalculator,
  LucideReceiptText,
} from '@lucide/angular';
import type { EspacioActivo } from './estado-espacio';

export interface Destino {
  nombre: string;
  ruta: string;
}
export interface Entrada extends Destino {
  icono: LucideIcon;
  hijos?: Destino[];
}
export interface Grupo {
  titulo: string;
  entradas: Entrada[];
}
function enlace(nombre: string, ruta: string, icono: LucideIcon): Entrada {
  return { nombre, ruta, icono };
}
function seccion(nombre: string, icono: LucideIcon, opciones: [string, string][]): Entrada {
  const hijos = opciones.map(([nombre, slug]) => ({
    nombre,
    ruta: slug.startsWith('/') ? slug : '/negocio/' + slug,
  }));
  return { nombre, icono, ruta: hijos[0].ruta, hijos };
}
const sistema: Grupo = {
  titulo: 'Sistema',
  entradas: [
    enlace('Notificaciones', '/notificaciones', LucideBell),
    enlace('Perfil', '/perfil', LucideUserRound),
    enlace('Configuración del negocio', '/configuracion-inicial', LucideSettings),
    enlace('Índice de vistas', '/indice', LucideLayoutGrid),
  ],
};
const principal = (espacio: EspacioActivo): Grupo => ({
  titulo: 'Principal',
  entradas: [enlace('Dashboard', '/' + espacio + '/panel', LucideLayoutDashboard)],
});
export const menus: Record<EspacioActivo, Grupo[]> = {
  negocio: [
    principal('negocio'),
    {
      titulo: 'Operación',
      entradas: [
        seccion('Inventario', LucidePackage, [
          ['Productos', 'productos'],
          ['Categorías', 'categorias'],
          ['Existencias', 'existencias'],
          ['Movimientos', 'movimientos'],
          ['Ajustes', 'ajustes'],
        ]),
        seccion('Ventas y pedidos', LucideShoppingCart, [
          ['Punto de venta', 'punto-venta'],
          ['Historial de ventas', 'ventas'],
          ['Pedidos', 'pedidos'],
          ['Cobros', 'cuentas-por-cobrar'],
          ['Devoluciones', 'devoluciones'],
          ['Clientes', 'clientes'],
        ]),
        seccion('Compras', LucideShoppingBag, [
          ['Historial de compras', 'compras'],
          ['Registrar compra', 'compras/nueva'],
          ['Proveedores', 'proveedores'],
          ['Cuentas por pagar', 'cuentas-por-pagar'],
        ]),
        seccion('Producción', LucideFactory, [
          ['Materias primas', 'materias-primas'],
          ['Recetas y costos', 'recetas'],
          ['Lotes', 'lotes'],
          ['Registrar producción', 'lotes/nuevo'],
        ]),
      ],
    },
    {
      titulo: 'Dinero',
      entradas: [
        seccion('Finanzas', LucideChartPie, [
          ['Caja', 'caja'],
          ['Ingresos y egresos', 'finanzas'],
          ['Categorías financieras', 'categorias-financieras'],
          ['Reportes', 'reportes'],
          ['Rendimiento', 'rendimiento'],
        ]),
        seccion('Cuentas', LucideWallet, [
          ['Cuentas y saldos', '/cuentas'],
          ['Transferencias', '/cuentas/transferencias'],
        ]),
      ],
    },
    sistema,
  ],
  personal: [
    principal('personal'),
    {
      titulo: 'Mi dinero',
      entradas: [
        enlace('Ingresos', '/personal/ingresos', LucideArrowDownLeft),
        enlace('Gastos', '/personal/gastos', LucideArrowUpRight),
        enlace('Categorías', '/personal/categorias', LucideTags),
        enlace('Cuentas', '/cuentas', LucideWallet),
        enlace('Transferencias', '/cuentas/transferencias', LucideArrowLeftRight),
      ],
    },
    {
      titulo: 'Planificación',
      entradas: [
        enlace('Calendario', '/personal/calendario', LucideCalendarDays),
        enlace('Presupuestos', '/personal/presupuestos', LucideChartNoAxesCombined),
        enlace('Gastos hormiga', '/personal/gastos-hormiga', LucideReceiptText),
        enlace('Simulador de ahorro', '/personal/simulador', LucideCalculator),
        enlace('Reportes', '/personal/reportes', LucidePiggyBank),
      ],
    },
    sistema,
  ],
};
const destinos: Destino[] = Object.values(menus)
  .flat()
  .flatMap((g) => g.entradas.flatMap((e) => e.hijos ?? [e]));
destinos.push(
  { nombre: 'Nuevo producto', ruta: '/negocio/productos/nuevo' },
  { nombre: 'Nuevo pedido', ruta: '/negocio/pedidos/nuevo' },
  { nombre: 'Cambiar de espacio', ruta: '/seleccionar-espacio' },
);
export const pantallas = [...new Map(destinos.map((p) => [p.ruta, p])).values()];
export function actual(ruta: string) {
  const camino = ruta.split(/[?#]/)[0];
  if (camino.startsWith('/negocio/pedidos/'))
    return pantallas.find((p) => p.ruta === '/negocio/pedidos');
  if (camino.startsWith('/negocio/productos/'))
    return pantallas.find((p) => p.ruta === '/negocio/productos');
  return (
    pantallas.find((p) => p.ruta === camino) ?? pantallas.find((p) => camino.startsWith(p.ruta + '/'))
  );
}
