import {
  LucideIcon,
  LucideSettings,
  LucidePackage,
  LucideShoppingCart,
  LucideFactory,
  LucideChartPie,
  LucidePiggyBank,
  LucideWallet,
} from '@lucide/angular';
export interface Vista {
  numero: string;
  nombre: string;
  ruta: string;
}
export interface Modulo {
  nombre: string;
  icono: LucideIcon;
  vistas: Vista[];
}
export const modulos: Modulo[] = [
  {
    nombre: 'Acceso y configuración',
    icono: LucideSettings,
    vistas: [
      { numero: '01', nombre: 'Inicio de sesión', ruta: '/iniciar-sesion' },
      { numero: '02', nombre: 'Recuperar contraseña', ruta: '/recuperar-contrasena' },
      { numero: '03', nombre: 'Configuración del negocio', ruta: '/configuracion-inicial' },
      { numero: '04', nombre: 'Selección de espacio', ruta: '/seleccionar-espacio' },
      { numero: '05', nombre: 'Mi perfil', ruta: '/perfil' },
      { numero: '06', nombre: 'Notificaciones', ruta: '/notificaciones' },
    ],
  },
  {
    nombre: 'Inventario',
    icono: LucidePackage,
    vistas: [
      { numero: '07', nombre: 'Dashboard del negocio', ruta: '/negocio/panel' },
      { numero: '08', nombre: 'Productos', ruta: '/negocio/productos' },
      { numero: '09', nombre: 'Detalle de producto', ruta: '/negocio/productos/:id' },
      { numero: '10', nombre: 'Crear o editar producto', ruta: '/negocio/productos/nuevo' },
      { numero: '11', nombre: 'Categorías', ruta: '/negocio/categorias' },
      { numero: '12', nombre: 'Existencias', ruta: '/negocio/existencias' },
      { numero: '13', nombre: 'Movimientos', ruta: '/negocio/movimientos' },
      { numero: '14', nombre: 'Ajustes', ruta: '/negocio/ajustes' },
    ],
  },
  {
    nombre: 'Ventas y pedidos',
    icono: LucideShoppingCart,
    vistas: [
      { numero: '15', nombre: 'Punto de venta', ruta: '/negocio/punto-venta' },
      { numero: '16', nombre: 'Historial de ventas', ruta: '/negocio/ventas' },
      { numero: '17', nombre: 'Pedidos', ruta: '/negocio/pedidos' },
      { numero: '18', nombre: 'Formulario de pedido', ruta: '/negocio/pedidos/nuevo' },
      { numero: '19', nombre: 'Detalle de pedido', ruta: '/negocio/pedidos/:id' },
      { numero: '20', nombre: 'Cobros', ruta: '/negocio/cuentas-por-cobrar' },
      { numero: '21', nombre: 'Devoluciones', ruta: '/negocio/devoluciones' },
      { numero: '22', nombre: 'Clientes', ruta: '/negocio/clientes' },
    ],
  },
  {
    nombre: 'Compras y producción',
    icono: LucideFactory,
    vistas: [
      { numero: '23', nombre: 'Historial de compras', ruta: '/negocio/compras' },
      { numero: '24', nombre: 'Registrar compra', ruta: '/negocio/compras/nueva' },
      { numero: '25', nombre: 'Proveedores', ruta: '/negocio/proveedores' },
      { numero: '26', nombre: 'Cuentas por pagar', ruta: '/negocio/cuentas-por-pagar' },
      { numero: '27', nombre: 'Materias primas', ruta: '/negocio/materias-primas' },
      { numero: '28', nombre: 'Recetas y costos', ruta: '/negocio/recetas' },
      { numero: '29', nombre: 'Lotes de producción', ruta: '/negocio/lotes' },
      { numero: '30', nombre: 'Registrar producción', ruta: '/negocio/lotes/nuevo' },
    ],
  },
  {
    nombre: 'Finanzas del negocio',
    icono: LucideChartPie,
    vistas: [
      { numero: '31', nombre: 'Caja', ruta: '/negocio/caja' },
      { numero: '32', nombre: 'Ingresos y egresos', ruta: '/negocio/finanzas' },
      { numero: '33', nombre: 'Categorías financieras', ruta: '/negocio/categorias-financieras' },
      { numero: '34', nombre: 'Reportes financieros', ruta: '/negocio/reportes' },
      { numero: '35', nombre: 'Rendimiento de productos', ruta: '/negocio/rendimiento' },
    ],
  },
  {
    nombre: 'Mi día a día',
    icono: LucidePiggyBank,
    vistas: [
      { numero: '36', nombre: 'Mi día a día', ruta: '/personal/panel' },
      { numero: '37', nombre: 'Ingresos personales', ruta: '/personal/ingresos' },
      { numero: '38', nombre: 'Gastos personales', ruta: '/personal/gastos' },
      { numero: '39', nombre: 'Categorías personales', ruta: '/personal/categorias' },
      { numero: '40', nombre: 'Calendario de pagos', ruta: '/personal/calendario' },
      { numero: '41', nombre: 'Gastos hormiga', ruta: '/personal/gastos-hormiga' },
      { numero: '42', nombre: 'Presupuestos', ruta: '/personal/presupuestos' },
      { numero: '43', nombre: 'Simulador de ahorro', ruta: '/personal/simulador' },
      { numero: '44', nombre: 'Reportes personales', ruta: '/personal/reportes' },
    ],
  },
  {
    nombre: 'Cuentas',
    icono: LucideWallet,
    vistas: [
      { numero: '45', nombre: 'Cuentas y saldos', ruta: '/cuentas' },
      { numero: '46', nombre: 'Transferencias', ruta: '/cuentas/transferencias' },
    ],
  },
];
