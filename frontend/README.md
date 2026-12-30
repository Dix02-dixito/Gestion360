# Gestión360 · Frontend

Las nueve fases incluyen las 46 vistas conectadas a la API ASP.NET Core, la navegación entre espacios, la biblioteca de componentes y el índice de vistas. Puedes configurar tu negocio, gestionar inventario, ventas, compras y producción, administrar las finanzas comerciales y personales, y transferir dinero entre cuentas.

## Instalación

Necesitas Node.js 22.22.3 o posterior de la rama 22, 24.15 o posterior de la rama 24, o 26 en adelante. El proyecto se comprobó con Node.js 24.22.3 y npm 11. Los archivos del cliente están incluidos. Java solo se necesita al regenerarlos.

1. Sigue la [instalación del backend](../README.md#instalación-limpia) para preparar la base, crear tu administrador e iniciar la API. El proxy de desarrollo apunta al puerto 5260. La recuperación por correo requiere SMTP.
2. Desde la carpeta `frontend`, instala las versiones fijadas e inicia Angular.

```bash
npm ci
npm start
```

Abre `http://localhost:4200` en tu equipo. Ingresa con el correo y la contraseña que elegiste al ejecutar `--crear-admin`. La primera vez puedes elegir **Usar Mi día a día** para organizar tus finanzas o completar el asistente de negocio, preferencias y cuentas. En ambos casos puedes empezar sin RUC y sin crear cuentas. Para agregar personas, sigue la [guía de altas independientes](../README.md#uso-con-familiares-y-amigos). Las cifras de tus paneles proceden de la API.

## Configuración de la API

| Archivo                       | Uso                                                                                                                                                                             |
| ----------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `src/entornos/environment.ts` | `environment.apiUrl` vale `/api/v1` para el mismo origen. Para una API externa, usa el origen HTTPS seguido de `/api/v1` y habilita el dominio de Angular en el CORS de la API. |
| `proxy.conf.json`             | Destino de desarrollo para `/api/**`. Reinicia Angular al cambiarlo.                                                                                                            |
| `openapi/gestion360.json`     | Contrato versionado con 248 operaciones. Cada ruta ya contiene `/api/v1`.                                                                                                       |

Si Visual Studio responde en `https://localhost:58529/health`, usa `https://localhost:58529` como destino del proxy local. El protocolo y el puerto deben coincidir. Para un certificado de desarrollo autofirmado, confía en él localmente o configura `"secure": false` solo en el proxy local de Angular. Reinicia `npm start` tras el cambio.

En producción sirve el contenido de `dist/gestion360/browser/` sobre HTTPS. Configura el servidor para reenviar las rutas de la aplicación a `index.html` y reserva `/api/` para el backend si comparten origen. Nunca incluyas claves JWT, credenciales de SQL Server ni secretos SMTP en la aplicación web.

## Cliente generado

Para regenerar el cliente con OpenAPI Generator 7.15.0, usa Java 17 o superior. El script descarga el JAR de Maven Central y comprueba su SHA-256. Si ya lo tienes, define la variable de entorno `OPENAPI_JAR` con su ruta.

```bash
npm run api
```

Para actualizar el contrato desde una instancia local, primero guarda su documento y después vuelve a generar.

```bash
curl --fail --silent --show-error http://127.0.0.1:5260/swagger/v1/swagger.json -o openapi/gestion360.json
npm run api
npm run verificar
```

El generador `typescript-angular` utiliza las plantillas ajustadas por `herramientas/generar-api.mjs` para generar servicios inyectables con parámetros nombrados y tipos estrictos. La carpeta `src/app/nucleo/api` se sustituye al regenerar. Mantén los cambios de integración fuera de esa carpeta.

## Estructura

- `src/app/nucleo` contiene el cliente, guards, interceptores, servicios de sesión, notificaciones y búsqueda, signals y utilidades.
- `src/app/diseno` reúne las estructuras de acceso y navegación, el menú y la barra superior.
- `src/app/compartido` agrupa componentes de interfaz, formularios, modelos, directivas y pipes.
- `src/app/paginas` reúne las vistas de acceso, configuración, inventario, ventas, compras, producción, finanzas, Mi día a día, cuentas y transferencias, el índice de vistas y la galería de desarrollo.
- `src/estilos` reúne los tokens, estilos base, animaciones, reglas responsive y tamaños de gráficos.

La aplicación usa Angular 22 con componentes standalone, OnPush y TypeScript estricto. Inter se sirve localmente. Los íconos provienen de `@lucide/angular`, sucesor oficial de `lucide-angular` compatible con Angular 22. Los menús y la confirmación usan CDK Overlay. Los gráficos usan Chart.js 4 y ng2-charts en las vistas que los necesitan.

## Las 46 vistas y sus rutas

Los endpoints de la tabla son relativos a `/api/v1`.

| Vista                        | Ruta                                                        | Componente                                                                               | Endpoints                                                                                                                                                                                                                                                                                                 |
| ---------------------------- | ----------------------------------------------------------- | ---------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 01 Inicio de sesión          | `/iniciar-sesion`                                           | InicioSesionComponent                                                                    | POST `/auth/login`, `/auth/refresh`, GET `/negocio/setup-status`, `/perfil`                                                                                                                                                                                                                               |
| 02 Recuperar contraseña      | `/recuperar-contrasena`                                     | RecuperarContrasenaComponent                                                             | POST `/auth/forgot-password`, `/auth/verify-code`, `/auth/reset-password`                                                                                                                                                                                                                                 |
| 03 Configuración del negocio | `/configuracion-inicial`                                    | ConfiguracionInicialComponent, ModalCuentaComponent                                      | GET `/negocio/setup-status`, GET y PUT `/negocio`, POST `/negocio/logo`, GET y POST `/cuentas`, GET `/archivos/{id}`, GET `/perfil`, PUT `/perfil/preferencias`                                                                                                                                           |
| 04 Selección de espacio      | `/seleccionar-espacio`                                      | SeleccionEspacioComponent                                                                | GET `/espacios/resumen`, `/perfil`, PUT `/perfil/preferencias`                                                                                                                                                                                                                                            |
| 05 Mi perfil                 | `/perfil`                                                   | PerfilComponent, DatosPerfilComponent                                                    | GET y PUT `/perfil`, PUT `/perfil/password`, `/perfil/preferencias`, POST `/perfil/avatar`, `/productos/importar`, GET `/archivos/{id}`, `/perfil/backup`, `/productos/plantilla-importacion`, POST `/auth/logout`                                                                                        |
| 06 Notificaciones            | `/notificaciones`                                           | NotificacionesComponent                                                                  | GET `/notificaciones`, `/notificaciones/exportar`, PATCH `/notificaciones/{id}/leer`, `/notificaciones/leer-todas`, DELETE `/notificaciones/{id}`, GET y PUT `/notificaciones/preferencias`                                                                                                               |
| 07 Dashboard del negocio     | `/negocio/panel`                                            | PanelNegocioComponent                                                                    | GET `/negocio/dashboard`, `/negocio/dashboard/exportar`                                                                                                                                                                                                                                                   |
| 08 Productos                 | `/negocio/productos`                                        | ListadoProductosComponent                                                                | GET `/productos`, `/categorias`, `/productos/exportar`, `/archivos/{id}`, PATCH `/productos/{id}/archivar` y `/restaurar`                                                                                                                                                                                 |
| 09 Detalle de producto       | `/negocio/productos/:id`                                    | DetalleProductoComponent, GaleriaProductoComponent                                       | GET `/productos/{id}`, `/proveedores/{id}`, `/inventario/movimientos`, `/inventario/movimientos/exportar`, `/archivos/{id}`, GET y POST `/productos/{id}/imagenes`, PATCH `/productos/{id}/imagenes/{imagenId}/principal`, DELETE `/productos/{id}/imagenes/{imagenId}`, PATCH `/productos/{id}/archivar` |
| 10 Crear o editar producto   | `/negocio/productos/nuevo`, `/negocio/productos/:id/editar` | FormularioProductoComponent                                                              | GET `/categorias`, `/proveedores`, `/negocio`, GET y PUT `/productos/{id}`, POST `/productos`, `/productos/{id}/imagenes`                                                                                                                                                                                 |
| 11 Categorías                | `/negocio/categorias`                                       | CategoriasProductosComponent                                                             | GET y POST `/categorias`, PUT `/categorias/{id}`, PATCH `/categorias/{id}/archivar` y `/restaurar`, GET `/categorias/exportar`                                                                                                                                                                            |
| 12 Existencias               | `/negocio/existencias`                                      | ExistenciasComponent                                                                     | GET `/inventario/existencias`, `/inventario/existencias/exportar`, `/categorias`, `/archivos/{id}`, PATCH `/productos/{id}/restaurar`                                                                                                                                                                     |
| 13 Movimientos               | `/negocio/movimientos`                                      | MovimientosInventarioComponent                                                           | GET `/inventario/movimientos`, `/inventario/movimientos/exportar`                                                                                                                                                                                                                                         |
| 14 Ajustes                   | `/negocio/ajustes`                                          | AjustesInventarioComponent                                                               | GET `/productos?estado=Activo`, `/archivos/{id}`, POST `/inventario/ajustes`                                                                                                                                                                                                                              |
| 15 Punto de venta            | `/negocio/punto-venta`                                      | PuntoVentaComponent, ModalVentaComponent                                                 | GET `/pos/productos`, `/pos/productos/exportar`, `/negocio`, `/clientes`, `/categorias`, `/archivos/{id}`, `/cuentas`, `/ventas/{id}/comprobante`, POST `/ventas`                                                                                                                                         |
| 16 Historial de ventas       | `/negocio/ventas`                                           | HistorialVentasComponent, PanelVentaComponent                                            | GET `/ventas`, `/ventas/exportar`, `/ventas/{id}`, `/ventas/{id}/comprobante`, `/clientes`, `/cuentas`, POST `/ventas/{id}/anular`, `/cobros`                                                                                                                                                             |
| 17 Pedidos                   | `/negocio/pedidos?vista=tablero`, `?vista=tabla`            | PedidosComponent, TableroPedidosComponent                                                | GET `/pedidos`, `/pedidos/kanban`, `/pedidos/exportar`, `/pedidos/kanban/exportar`, `/clientes`, PATCH `/pedidos/{id}/estado`, `/pedidos/{id}/archivar`, `/pedidos/{id}/restaurar`                                                                                                                        |
| 18 Formulario de pedido      | `/negocio/pedidos/nuevo`, `/negocio/pedidos/:id/editar`     | FormularioPedidoComponent                                                                | GET `/clientes`, `/productos`, `/archivos/{id}`, `/cuentas`, `/negocio`, `/pedidos/{id}`, POST `/pedidos`, PUT `/pedidos/{id}`                                                                                                                                                                            |
| 19 Detalle de pedido         | `/negocio/pedidos/:id`                                      | DetallePedidoComponent                                                                   | GET `/pedidos/{id}`, `/ventas/{id}`, `/cuentas`, PATCH `/pedidos/{id}/estado`, POST `/pedidos/{id}/cancelar`, `/cobros`                                                                                                                                                                                   |
| 20 Cobros                    | `/negocio/cuentas-por-cobrar`                               | CobrosComponent, ModalOperacionComponent                                                 | GET `/cuentas-por-cobrar`, `/cuentas-por-cobrar/exportar`, `/clientes`, `/cuentas`, `/ventas/{id}`, POST `/cobros`                                                                                                                                                                                        |
| 21 Devoluciones              | `/negocio/devoluciones`                                     | DevolucionesComponent, EditorDevolucionComponent, AprobarDevolucionComponent             | GET `/ventas`, `/ventas/{id}`, `/pedidos/{id}`, `/cuentas`, `/devoluciones/exportar`, GET y POST `/devoluciones`, PUT `/devoluciones/{id}`, POST `/devoluciones/{id}/aprobar` y `/rechazar`, PATCH `/devoluciones/{id}/archivar` y `/restaurar`                                                           |
| 22 Clientes                  | `/negocio/clientes`, `/negocio/clientes/:id`                | ClientesComponent, PaginaMantenimientoComponent                                          | GET y POST `/clientes`, GET `/clientes/exportar`, GET y PUT `/clientes/{id}`, PATCH `/clientes/{id}/archivar`, `/clientes/{id}/restaurar`                                                                                                                                                                 |
| 23 Historial de compras      | `/negocio/compras`                                          | HistorialComprasComponent, PanelCompraComponent                                          | GET `/compras`, `/compras/{id}`, `/compras/exportar`, `/proveedores`, `/archivos/{id}`, POST `/compras/{id}/adjunto`, `/compras/{id}/anular`                                                                                                                                                              |
| 24 Registrar compra          | `/negocio/compras/nueva`                                    | FormularioCompraComponent, EditorCostosComponent                                         | GET `/proveedores`, `/productos`, `/materias-primas`, `/cuentas`, POST `/compras`                                                                                                                                                                                                                         |
| 25 Proveedores               | `/negocio/proveedores`                                      | ProveedoresComponent, PaginaMantenimientoComponent                                       | GET y POST `/proveedores`, PUT `/proveedores/{id}`, PATCH `/proveedores/{id}/archivar`, `/proveedores/{id}/restaurar`, GET `/proveedores/exportar`                                                                                                                                                        |
| 26 Cuentas por pagar         | `/negocio/cuentas-por-pagar`                                | CuentasPorPagarComponent, ModalOperacionComponent                                        | GET `/cuentas-por-pagar`, `/cuentas-por-pagar/exportar`, `/proveedores`, `/cuentas`, `/compras/{id}`, POST `/pagos-proveedor`                                                                                                                                                                             |
| 27 Materias primas           | `/negocio/materias-primas`                                  | MateriasPrimasComponent, PaginaMantenimientoComponent                                    | GET `/proveedores`, GET y POST `/materias-primas`, PUT `/materias-primas/{id}`, PATCH `/materias-primas/{id}/archivar`, `/materias-primas/{id}/restaurar`, GET `/materias-primas/exportar`                                                                                                                |
| 28 Recetas y costos          | `/negocio/recetas`                                          | RecetasCostosComponent, EditorRecetaComponent, SimuladorPrecioComponent                  | GET y POST `/recetas`, GET y PUT `/recetas/{id}`, PATCH `/recetas/{id}/archivar` y `/restaurar`, GET `/productos`, `/materias-primas`, `/recetas/{id}/costeo`, `/recetas/{id}/simular-precio?precio=…`. Listado, costeo y simulación admiten `/exportar`.                                                 |
| 29 Lotes de producción       | `/negocio/lotes`                                            | LotesProduccionComponent, DetalleLoteComponent, TerminarLoteComponent                    | GET `/lotes`, `/lotes/{id}`, `/lotes/exportar`, `/recetas`, `/productos`, POST `/lotes/{id}/terminar`                                                                                                                                                                                                     |
| 30 Registrar producción      | `/negocio/lotes/nuevo`, `?recetaId=…`                       | RegistroProduccionComponent, ResultadoProduccionComponent                                | GET `/recetas`, `/recetas/{id}/costeo`, `/recetas/{id}/disponibilidad?lotes=…`, `/recetas/{id}/disponibilidad/exportar`, POST `/lotes`                                                                                                                                                                    |
| 31 Caja                      | `/negocio/caja`                                             | CajaComponent, CierreCajaComponent, MovimientosCajaComponent, DetalleMovimientoComponent | GET `/caja/resumen`, `/caja/movimientos`, `/caja/cierres`, POST `/caja/cierre`, `/caja/movimientos/{id}/anular`, GET `/cuentas`, `/archivos/{id}`, PATCH `/finanzas/movimientos/{id}/detener-recurrencia`                                                                                                 |
| 32 Ingresos y egresos        | `/negocio/finanzas`, `?tipo=Egreso`                         | IngresosEgresosComponent, MovimientosCajaComponent, DetalleMovimientoComponent           | GET `/cuentas`, `/finanzas/categorias`, `/caja/movimientos`, POST `/finanzas/comprobantes`, `/finanzas/movimientos`, GET `/archivos/{id}`, PATCH `/finanzas/movimientos/{id}/detener-recurrencia`, POST `/caja/movimientos/{id}/anular`                                                                   |
| 33 Categorías financieras    | `/negocio/categorias-financieras`                           | CategoriasFinancierasComponent, PaginaMantenimientoComponent                             | GET y POST `/finanzas/categorias`, PUT `/finanzas/categorias/{id}`, PATCH `/finanzas/categorias/{id}/archivar`, `/finanzas/categorias/{id}/restaurar`                                                                                                                                                     |
| 34 Reportes financieros      | `/negocio/reportes`                                         | ReportesFinancierosComponent                                                             | GET `/reportes/estado-resultados`, `/reportes/comparativo-mensual`, `/reportes/margen-mensual`, `/reportes/ventas-por-metodo`, `/reportes/financiero/exportar`                                                                                                                                            |
| 35 Rendimiento de productos  | `/negocio/rendimiento`                                      | RendimientoProductosComponent                                                            | GET `/categorias`, `/reportes/rendimiento-productos`, `/reportes/recomendaciones`                                                                                                                                                                                                                         |
| 36 Mi día a día              | `/personal/panel`                                           | PanelPersonalComponent                                                                   | GET `/personal/dashboard`, `/personal/dashboard/exportar`                                                                                                                                                                                                                                                 |
| 37 Ingresos personales       | `/personal/ingresos`                                        | IngresosPersonalesComponent                                                              | GET y POST `/personal/ingresos`, PUT `/personal/ingresos/{id}`, PATCH `/personal/ingresos/{id}/archivar` y `/restaurar`, GET `/personal/ingresos/exportar`, GET `/cuentas`, `/personal/categorias`                                                                                                        |
| 38 Gastos personales         | `/personal/gastos`                                          | GastosPersonalesComponent                                                                | GET y POST `/personal/gastos`, PUT `/personal/gastos/{id}`, PATCH `/personal/gastos/{id}/archivar` y `/restaurar`, GET `/personal/gastos/exportar`, GET `/cuentas`, `/personal/categorias`                                                                                                                |
| 39 Categorías personales     | `/personal/categorias`                                      | CategoriasPersonalesComponent                                                            | GET y POST `/personal/categorias`, PUT `/personal/categorias/{id}`, PATCH `/personal/categorias/{id}/archivar` y `/restaurar`, GET `/personal/categorias/exportar`                                                                                                                                        |
| 40 Calendario de pagos       | `/personal/calendario`                                      | CalendarioPagosComponent                                                                 | GET `/personal/calendario`, `/personal/calendario/exportar`, GET y POST `/personal/recordatorios`, PUT `/personal/recordatorios/{id}`, PATCH `/personal/recordatorios/{id}/archivar` y `/restaurar`, GET `/personal/recordatorios/exportar`                                                               |
| 41 Gastos hormiga            | `/personal/gastos-hormiga`                                  | GastosHormigaComponent                                                                   | GET y POST `/personal/gastos-hormiga`, PUT `/personal/gastos-hormiga/{id}`, PATCH `/personal/gastos-hormiga/{id}/archivar` y `/restaurar`, GET `/personal/gastos-hormiga/exportar`, GET `/personal/categorias`, `/personal/gastos-hormiga/analisis` y `/analisis/exportar`                                |
| 42 Presupuestos              | `/personal/presupuestos`                                    | PresupuestosComponent                                                                    | GET `/personal/presupuestos`, `/personal/presupuestos/exportar`, PUT `/personal/presupuestos/{categoriaId}`, POST `/personal/presupuestos/copiar`                                                                                                                                                         |
| 43 Simulador de ahorro       | `/personal/simulador`                                       | SimuladorAhorroComponent                                                                 | POST `/personal/simulador`, `/personal/metas`                                                                                                                                                                                                                                                             |
| 44 Reportes personales       | `/personal/reportes`                                        | ReportesPersonalesComponent                                                              | GET `/personal/reportes`, `/personal/reportes/exportar`                                                                                                                                                                                                                                                   |
| 45 Cuentas y saldos          | `/cuentas`                                                  | CuentasSaldosComponent, ModalCuentaComponent, DetalleCuentaComponent                     | GET y POST `/cuentas`, GET y PUT `/cuentas/{id}`, GET `/cuentas/resumen`, `/cuentas/{id}/movimientos`, PATCH `/cuentas/{id}/archivar` y `/restaurar`, GET `/cuentas/exportar`                                                                                                                             |
| 46 Transferencias            | `/cuentas/transferencias`                                   | TransferenciasComponent, FormularioTransferenciaComponent, DetalleTransferenciaComponent | GET `/cuentas`, GET y POST `/transferencias`, GET `/transferencias/{id}`, `/transferencias/exportar`                                                                                                                                                                                                      |
| Índice de vistas             | `/indice`                                                   | IndiceVistasComponent, ElegirRegistroComponent                                           | GET `/productos`, `/pedidos`, POST `/auth/logout` si confirmas salir para abrir una vista pública                                                                                                                                                                                                         |
| Navegación protegida         | Rutas con sesión                                            | EstructuraPrincipalComponent, MenuLateralComponent, BarraSuperiorComponent               | GET `/perfil`, GET `/notificaciones`, PATCH `/notificaciones/{id}/leer`, POST `/auth/logout`                                                                                                                                                                                                              |
| Buscador global              | Barra superior                                              | BarraSuperiorComponent                                                                   | GET `/productos`, `/clientes`, `/pedidos`                                                                                                                                                                                                                                                                 |
| Galería de desarrollo        | `/componentes`                                              | ComponentesComponent, PaginaMantenimientoComponent                                       | GET y POST `/clientes`, PUT `/clientes/{id}`, PATCH `/clientes/{id}/archivar` y `/restaurar`, GET `/clientes/exportar`                                                                                                                                                                                    |
| Controles de la galería      | `/componentes`                                              | ModalOperacionComponent, SubidaImagenComponent                                           | GET `/cuentas-por-cobrar`, `/cuentas-por-pagar`, `/cuentas`, `/archivos/{id}`, POST `/cobros`, `/pagos-proveedor`, `/perfil/avatar`                                                                                                                                                                       |

## Cuentas, transferencias e índice

- En **Cuentas y saldos** revisa el patrimonio de ambos espacios. Puedes crear o editar una cuenta, consultar movimientos por periodo y exportar las cuentas filtradas. Para archivar una cuenta debes dejar su saldo en cero. Usa el filtro Archivado para restaurarla.
- Desde una cuenta elige **Transferir** para precargar el origen. Escoge otra cuenta activa, escribe el importe y el concepto, revisa los saldos proyectados y confirma. De negocio a personal se registra un retiro del propietario. De personal a negocio se registra un aporte. La transferencia interna mantiene el dinero en el mismo espacio.
- En **Índice de vistas** busca por número, módulo o nombre. Para abrir el detalle de producto o pedido primero selecciona un registro existente. Para abrir una pantalla pública desde la sesión actual confirma el cierre de sesión.

### Comprobación de la interfaz

Ejecuta `npm run verificar` para revisar formato, ESLint, tipos, pruebas y compilación de producción. En el navegador revisa las vistas a 390, 960 y 1280 px de ancho. Comprueba el menú móvil y el desplazamiento interno de las tablas. En una base de pruebas crea dos cuentas en espacios distintos, intenta transferir más que el saldo, cancela una operación y luego confirma otra. Verifica los dos saldos, el historial y las exportaciones. El patrimonio total debe conservarse.

## Inventario

Los ocho indicadores del dashboard, el desglose semanal, las categorías y las clasificaciones corresponden al período elegido. Las series mensuales muestran seis meses, con cierre en el mes anterior cuando se elige ese período. La descarga del dashboard usa el período elegido. El gráfico de cada producto permite alternar entre soles y unidades.

Las tablas de productos y existencias comparten filtros por categoría, situación y estado. En Existencias, las tarjetas suman todas las páginas filtradas. La barra de nivel se llena al alcanzar la mayor de dos referencias, el stock inicial y el doble del mínimo, con una base mínima de una unidad. La insignia refleja la situación calculada por la API. Para restaurar un producto o una categoría, filtra por «Archivado».

El margen se calcula sobre el precio de venta. El alta utiliza el stock mínimo del negocio como valor inicial. Si falla la carga de una imagen tras guardar, puedes reintentar la subida sin repetir el alta. Desde la ficha puedes añadir imágenes, elegir la principal y eliminar una imagen previa confirmación.

«Reponer» abre un ajuste positivo para corregir un conteo. Una compra a proveedor se registra por separado en «Registrar compra». Los ajustes manuales requieren un producto activo, una cantidad entera positiva, un motivo y confirmación. Al editar o ajustar se envía `rowVersion`. Si la API devuelve 409, vuelve a cargar los valores antes de confirmar un nuevo cambio.

El historial de movimientos es de solo lectura. Al abrir una fila puedes ver el documento de origen. Las fechas explícitas reemplazan el período global para la consulta y la exportación.

## Ventas y pedidos

### Venta directa

Busca un producto activo por nombre o SKU o elige una categoría. Cada clic agrega una unidad hasta agotar las existencias. El carrito agrupa las líneas del mismo producto. El resumen descuenta la rebaja antes de calcular el IGV del 18 % y respeta la configuración de precios del negocio.

En «Cobrar» elige la cuenta del negocio, el medio de pago y el importe recibido. Solo el efectivo admite vuelto. Para dejar saldo pendiente, selecciona un cliente y habilita las ventas al crédito en la configuración del negocio. Si omites el vencimiento, la API aplica 30 días. Tras el registro puedes descargar el comprobante PDF. También está disponible en el panel de detalle del historial, donde puedes cobrar el saldo o solicitar la anulación con confirmación.

### Preparación y entrega

1. En «Nuevo pedido» elige cliente, canal y entrega en hora de Lima. Agrega los productos. La aplicación avisa si faltan unidades para entregar. El descuento de stock se realiza en la entrega.
2. Si recibes un anticipo, selecciona la cuenta y el método de pago. El importe está limitado al total. Solo puedes editar un pedido pendiente. El anticipo original se conserva y, si ya existen pagos, el cliente queda bloqueado. Registra los abonos posteriores desde el detalle o desde Cobros.
3. Arrastra la tarjeta por el asa o usa el botón de avance. El orden es Pendiente → En preparación → Listo → Entregado. La entrega requiere confirmación y genera una venta vinculada. El detalle muestra la línea de tiempo y toma el saldo de la venta al entregar.
4. Para cancelar un pedido abierto, confirma la operación en el detalle. Si tenía pagos, la API genera una devolución pendiente. Usa la vista de tabla para consultar también los pedidos cancelados, archivar pedidos cerrados o restaurarlos.

### Cobros, devoluciones y clientes

El modal de cobro valida el importe frente al saldo del documento. En una devolución, busca la venta y elige un producto. El selector muestra las unidades disponibles después de descontar solicitudes pendientes, en revisión y aprobadas, incluidas las aprobadas archivadas. Al editar, excluye la propia solicitud del cálculo. Para aprobar un reembolso positivo elige una cuenta del negocio con saldo suficiente.

Las búsquedas de clientes y pedidos de la barra superior abren sus fichas directamente. Las tablas conservan los filtros. Las fechas explícitas tienen prioridad sobre el período global, también al exportar. Las miniaturas usan las imágenes de la API y muestran un ícono según el producto cuando no tiene imagen.

## Compras y producción

### Registrar y pagar una compra

1. Elige el proveedor activo, la fecha de Lima y el número de comprobante. Puedes combinar productos y materias primas. El editor precarga el costo del catálogo y permite ajustarlo por línea. Para repetir un artículo, edita su cantidad.
2. Ingresa costos unitarios finales, con IGV incluido. La API suma los importes de las líneas redondeados a céntimos. El resumen desglosa la base y el IGV del 18 % bajo el supuesto de que todos los artículos están gravados. La API persiste el total y los costos unitarios.
3. Al contado, selecciona una cuenta del negocio con saldo suficiente. A crédito, elige 15 o 30 días. La pantalla anticipa el vencimiento y la API registra la obligación. Ambas opciones incorporan las existencias al guardar.
4. Desde el historial abre una fila para adjuntar una foto o un PDF de hasta 5 MB, descargar el comprobante y revisar pagos. Reemplazar un adjunto o anular la compra requiere confirmación. La anulación revierte las entradas y los pagos si la API valida la operación.

En Cuentas por pagar, el período corresponde al vencimiento. Por ejemplo, una compra a 30 días del 15 de enero vence el 14 de febrero. Selecciona las fechas que incluyan ese día para localizarla. El modal permite abonos parciales o el pago completo y valida el saldo del documento y de la cuenta de origen.

### Costear una receta y producir

- Para las materias primas usa cantidades enteras en `und` y hasta dos decimales en `kg`, `g`, `l` o `m`. Modificar el stock registra el ajuste correspondiente. La API protege los cambios de unidad cuando ya hay existencias, movimientos o recetas.
- En Recetas y costos selecciona el producto final, su rendimiento por lote, materiales, mano de obra y costos indirectos. El costo unitario y el margen se calculan en la API. El simulador permite probar precios sin modificar el producto. La lista, el costeo y la simulación tienen descargas independientes.
- «Producir» abre la receta seleccionada. Al cambiar el número de lotes se consulta la disponibilidad y se muestran las cantidades necesarias, el saldo de cada insumo y los faltantes. El registro se bloquea si falta algún material.
- «Iniciar lote» consume los insumos. Desde Lotes de producción, «Terminar lote» registra las unidades obtenidas, las falladas y el motivo si hubo pérdidas. Solo se añade al producto final la cantidad obtenida. El cierre envía `rowVersion` y conserva los costos históricos del lote. Si ya conoces el resultado, activa «Terminar al registrar» para hacer ambas operaciones juntas.

## Finanzas del negocio

### Caja y cierre

El resumen y el flujo diario corresponden al período de la barra superior. Cada cuenta muestra el saldo actual y el saldo al finalizar ese período. El flujo neto incorpora transferencias y ajustes por anulaciones. Los filtros de la tabla se aplican al listado y a su descarga. Si indicas fechas en el listado, tienen prioridad sobre el período global.

En «Cerrar caja» elige la cuenta e ingresa el monto contado, incluso si es cero. La diferencia se calcula contra el saldo actual. El servidor guarda el arqueo con su fecha y observación y conserva el saldo de la cuenta. Si cambió la versión de la cuenta, actualiza el saldo y revisa la diferencia antes de volver a confirmar. En «Historial de cierres» selecciona un período que incluya el día del arqueo.

### Ingresos y egresos

Selecciona Ingreso o Egreso, categoría, cuenta, monto y fecha de Lima. La acción «Registrar gasto» del panel abre el formulario en Egreso. Puedes adjuntar un PDF, JPG, PNG o WebP de hasta 5 MB. «Repetir cada mes» programa los próximos movimientos desde la fecha indicada. Abre el movimiento original en el listado para descargar el comprobante o detener la programación. La ejecución mensual corresponde al servidor.

La anulación requiere confirmación. En una transferencia revierte ambas cuentas y en un abono a proveedor reabre la deuda. Las operaciones vinculadas a ventas, pedidos, compras o devoluciones se corrigen desde el documento correspondiente. Las categorías muestran su acumulado y participación por tipo durante el mes actual en Lima, conforme al contrato de la API. Si una categoría tiene movimientos debe conservar su tipo.

### Reportes y rendimiento

Elige «Últimos 6 meses» para comparar resultados entre meses. El estado de resultados separa devoluciones, costos, ingresos y gastos. El IGV facturado es informativo. La vista distingue las ventas por método de los cobros recibidos. «Exportar reporte» ofrece el informe financiero completo y cada bloque tiene su propia descarga.

En Rendimiento, las burbujas y los conteos usan todos los productos del filtro de la primera tabla. El color y tamaño representan la clase ABC definida por el backend sobre las ventas del catálogo completo. La clasificación se conserva al buscar un SKU. Las recomendaciones de reposición o liquidación tienen filtros independientes y consideran el ritmo de los últimos 30 días. Selecciona una fila para abrir la ficha del producto.

Los listados, el resumen y los informes disponen de GET en la ruta de consulta con el sufijo `/exportar`. Conservan criterios y orden, omiten la paginación y agregan `formato=xlsx|csv|pdf`.

## Mi día a día

- El panel y los reportes siguen el periodo de la barra superior. En ingresos y gastos, las fechas de los filtros tienen prioridad. El formulario ofrece cuentas personales y categorías del tipo correspondiente.
- El calendario, los gastos hormiga, los presupuestos y el simulador trabajan por mes. El selector de cada vista permite cambiarlo. En el calendario elige un día para ver sus eventos y agregar un recordatorio con esa fecha. Las fechas se interpretan en Lima.
- En Presupuestos edita el límite de cada categoría y consulta el importe disponible por día. Las alertas distinguen el 85 % del 100 %. La copia al mes siguiente conserva los límites que ya existen en el destino.
- El simulador calcula el ahorro mensual y anual por gasto. Cambiar la reducción general restablece los ajustes individuales. La proyección compara el ahorro adicional con el que ya tenías. Solo «Guardar meta» registra el objetivo. Simular no modifica saldos.
- En Reportes selecciona «Últimos 6 meses» para comparar las categorías y la tasa de ahorro de varios meses. El botón «Exportar» usa el periodo seleccionado.

## Acceso y configuración

Tras el inicio de sesión, `/inicio` consulta el avance del asistente y las preferencias del administrador. Si falta algún paso, abre la configuración del negocio. Cuando el asistente está completo, conserva un enlace interno válido o abre el panel preferido. Si no hay una preferencia guardada, muestra la selección de espacio. El menú del avatar permite volver a la selección. El interruptor «Usar este espacio al iniciar sesión» guarda la elección en la API.

La configuración guarda los pasos de forma consecutiva. El primero permite dejar vacío el RUC, igual que el formulario de proveedores. Si escribes un número, se validan sus 11 dígitos. Puedes agregarlo o quitarlo al editar. El segundo configura soles, IGV, stock mínimo, avisos y crédito. El logo se sube al seleccionarlo y se vuelve a consultar la versión del negocio. El tercero permite registrar cuentas. El botón «Guardar cuenta» las crea en la API inmediatamente.

Desde Perfil puedes cambiar el correo con la contraseña actual, actualizar la foto y elegir idioma, zona horaria, avisos y espacio de inicio. Después de cambiar la contraseña debes volver a iniciar sesión. Los importes se presentan en soles y las fechas de negocio en horario de Lima.

En Datos puedes descargar un respaldo de 15 hojas e importar productos con una plantilla XLSX de hasta 5 MB. Las categorías y proveedores admitidos están en la hoja Referencias. «Borrar datos locales» requiere confirmación, cierra la sesión y limpia filtros, espacio y estado del menú en este navegador. Los registros del servidor se conservan. El contrato OpenAPI actual carece de una operación de borrado general de la cuenta.

La bandeja y la campana comparten el estado de lectura. Al filtrar por espacio, «Marcar todas como leídas» se aplica a ese espacio. Al abrir un aviso, la aplicación usa el destino devuelto por la API. Las preferencias de los avisos y del perfil comparten versión en el servidor.

## Uso de la biblioteca de componentes

Ejecuta `npm start` y visita `http://localhost:4200/componentes`. La ruta requiere autenticación y solo se registra en desarrollo. Crea un administrador en una base de pruebas aislada. Las altas, ediciones, cambios de estado, cobros, pagos y cargas de avatar modifican los datos de esa API. Los seis gráficos de la galería, los eventos del calendario y la línea de tiempo usan ejemplos locales.

### Tablas y mantenimiento

La pestaña Mantenimiento usa `ConfiguracionClientes` como ejemplo completo de `Mantenimiento<ClienteDto>`. Define columnas, filtros, campos, indicadores, detalle y funciones del cliente OpenAPI. La plantilla de la primera columna añade las iniciales del cliente. La cantidad de clientes incluye todos los resultados filtrados. Los otros indicadores se calculan con los registros de la página indicada.

- Usa `g-pagina-mantenimiento` con `[configuracion]` para combinar la tabla, el panel de detalle o edición, las acciones adicionales y la confirmación al archivar o restaurar. El adaptador de clientes conserva `rowVersion` al editar.
- Para un listado independiente, pasa a `g-tabla-datos` una `clave` única, `titulo`, `columnas` y una `fuente` que convierta `ConsultaTabla` en un observable de `PaginaResultado<T>`. Puedes añadir `filtros`, `acciones` y `exportar`. Una columna personalizada acepta una plantilla con `let-fila` y `let-valor="valor"`. El evento `seleccionar` se activa al pulsar la fila o presionar Intro.
- La búsqueda espera 300 ms y descarta respuestas anteriores. El estado de página, orden y filtros se conserva en memoria por sesión, espacio y tabla al navegar. El período global forma parte de la consulta y se envía a los endpoints que lo admiten. Los clientes se filtran por tipo, estado y búsqueda.
- `crearFormulario(campos, valores)` genera un formulario reactivo para `g-formulario-dinamico`. La configuración permite campos de texto, teléfono, correo, contraseña, fecha, color, área de texto, selectores, números e interruptores, con valores iniciales y validadores propios.

### Modales y paneles

`ServicioModal.confirmar({ titulo, texto, peligro })` devuelve una `Promise<boolean>`. Al cancelar, pulsar Escape o hacer clic en el fondo devuelve `false`. El foco queda dentro del diálogo y vuelve al elemento de origen al cerrar. `ServicioModal.cobrar(deuda)` y `ServicioModal.pagar(cuentaPorPagar)` consultan cuentas activas del negocio y envían el monto, la cuenta y la versión del documento. El pago valida además el saldo disponible.

Para abrir un panel, usa `ServicioPanelLateral.abrir(Componente, datos)`. El componente implementa `ContenidoCapa<D, R>` con `readonly capa = inyectarCapa<D, R>()`. Lee la entrada con `capa.datos` y termina con `capa.cerrar(resultado)` o `capa.cancelar()`. Los selectores `[pie]`, `[accionesTarjeta]` y `[acciones]` colocan los controles en el pie del diálogo o panel, la cabecera de una tarjeta y el encabezado de la página, respectivamente.

### Archivos y gráficos

- `ServicioExportacion.abrir({ titulo, descargar })` recibe una función por formato que devuelve `Observable<HttpResponse<Blob>>`. La tabla conserva los filtros y el orden al exportar todas las páginas. La vista previa lee las primeras cinco filas y seis columnas del CSV. «Copiar para Excel» usa todas las filas, separa los campos con tabulaciones y protege las celdas que podrían ejecutar fórmulas. Las descargas XLSX, CSV y PDF toman el nombre de `Content-Disposition`. Si la API está en otro origen, expón esa cabecera mediante CORS.
- `g-subida-imagen` recibe un destino de tipo `avatar`, `logo` o `producto` con su identificador. Acepta PNG, JPEG y WebP de hasta 5 MB. Comprueba la firma y la decodificación antes de mostrar la vista previa. El evento `cambio` entrega el archivo y `subida` devuelve el DTO guardado. Usa `[inmediata]="true"` para subir al seleccionar. Con la opción predeterminada se espera al botón de subida o a la llamada `subir(destino)`. El cliente usa FormData y eventos de progreso. La miniatura WebP se obtiene con autenticación.
- `g-grafico` acepta `configuracion`, `etiqueta` accesible y `tamano` de valor `sm`, `normal` o `lg`. Los tipos son `linea`, `barras`, `horizontales`, `dona`, `burbuja` y `combinado`. Al cambiar de período, espacio o tipo se crea un nuevo gráfico. Si solo cambian los datos se actualiza el existente. Se respeta la preferencia del sistema para reducir animaciones.

## Sesión y errores

«Recordarme» utiliza `localStorage`. Sin esa opción, la sesión se guarda en `sessionStorage`. El interceptor envía el token solo a las rutas privadas del origen configurado. Ante varios 401 comparte una renovación y reintenta cada solicitud una vez. Cuando hay Web Locks, las pestañas coordinan la rotación de sesiones persistentes. Si la renovación falla, se descarta la sesión. Usa HTTPS y protege la aplicación frente a la ejecución de scripts de terceros, ya que el almacenamiento web es accesible desde JavaScript del mismo origen.

Para asignar errores de validación, pasa `{ context: contextoFormulario(formulario) }` como opciones del método generado. El interceptor admite campos anidados y listas, por ejemplo `items[0].cantidad`. La vista puede leer `control.getError('servidor')`. Las notificaciones de error generales se muestran durante 3,2 segundos.

## Comprobaciones

```bash
npm run verificar
```

Este comando ejecuta Prettier en modo de comprobación, ESLint, la revisión de tipos y plantillas de toda la biblioteca con `npm run tipos`, las pruebas de Vitest y la compilación optimizada. Para formatear los archivos propios, usa `npm run formato`. Para compilar por separado, usa `npm run build`.
