# Gestión360

Aplicación en español para administrar un negocio y las finanzas personales de su propietario. Moneda PEN, IGV del 18 % y calendario de Lima.

El [frontend Angular](frontend/README.md) reúne las 46 vistas de las nueve fases.

**Backend, fases 1 a 7.** Incluye el modelo de datos, migraciones SQL Server, alta local del administrador, autenticación JWT, perfil, configuración del negocio, resumen de espacios, notificaciones, imágenes, inventario, ventas, pedidos, cobranza, devoluciones, compras, proveedores, cuentas por pagar, materias primas, recetas, producción, caja, cuentas, transferencias, reportes financieros, finanzas personales, calendario, presupuestos, simulador de ahorro, exportaciones, Hangfire, Serilog, Docker Compose y documentación interactiva.

[Inicio con Docker](#docker-compose-para-desarrollo) · [Integración Angular](#integración-angular) · [46 vistas](#mapa-de-las-46-vistas-de-angular) · [Diagrama ER](#esquema-entidad-relación)

## Primer inicio

Instala el SDK de .NET 10 y usa una instancia de SQL Server 2022 con una base de desarrollo aislada. El usuario de migración necesita permisos para crear la base si todavía no existe y para modificar su esquema. Ejecuta desde la carpeta de `Gestion360.slnx`.

```bash
dotnet tool restore
dotnet restore
dotnet build
dotnet test --no-build
```

Los comandos anteriores usan Debug. ImageSharp 3.2.1 requiere una licencia válida de [Six Labors](https://sixlabors.com/pricing/) para compilar Release. Configura la variable de compilación `SixLaborsLicenseKey` o apunta `SixLaborsLicenseFile` al archivo de licencia fuera del repositorio. Si la licencia se limita al ensamblado, debe cubrir `Gestion360.Infrastructure`. Con la licencia disponible, usa `dotnet build -c Release` y `dotnet test -c Release --no-build`.

| Variable | Uso |
| --- | --- |
| `ConnectionStrings__Gestion360` | Cadena de conexión ADO.NET para SQL Server. Obligatoria para el host y para aplicar migraciones. |
| `DOTNET_ENVIRONMENT` | Usa `Development` en local y `Production` en el servidor. |
| `Cors__OrigenProduccion` | Origen HTTPS de Angular sin barra final. En desarrollo se permite también `http://localhost:4200`. |
| `ASPNETCORE_URLS` | Dirección del host de desarrollo. |
| `Jwt__Clave` | Secreto aleatorio de al menos 32 bytes UTF-8. Obligatorio fuera de Development para iniciar la API. En desarrollo, si falta, se genera uno efímero y los JWT se invalidan al reiniciar. |
| `Jwt__Emisor`, `Jwt__Audiencia` | Valores predeterminados `Gestion360.Api` y `Gestion360.Angular`. |
| `Smtp__Host`, `Smtp__Puerto`, `Smtp__Remitente` | Servidor, puerto y correo de origen. Usa STARTTLS en 587 por defecto o TLS directo en 465. Sin configuración, solicitar un código devuelve 503. |
| `Smtp__Usuario`, `Smtp__Password` | Credenciales del servidor de correo si exige autenticación. |
| `Storage__Ruta` | Ruta absoluta o relativa a la raíz de la API. Por defecto `wwwroot/uploads`. |

Proporciona la conexión mediante el gestor de secretos del entorno. Ejemplo de formato con autenticación integrada y certificado válido para el servidor:

```text
Server=sql.example.com,1433;Database=Gestion360Dev;Integrated Security=True;Encrypt=True
```

En Bash puedes leer una cadena de conexión sin guardarla en el historial.

```bash
read -rsp 'Cadena SQL Server: ' ConnectionStrings__Gestion360
export ConnectionStrings__Gestion360
echo
dotnet run --project Gestion360.Api -- --migrar
```

## Instalación limpia

Una instalación nueva empieza sin usuarios, negocio, cuentas, movimientos ni productos. Los datos ficticios solo existen en el proyecto de pruebas. Para usar una base nueva en Windows con la instancia local predeterminada, ejecuta desde la raíz en PowerShell.

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5260'
$env:ConnectionStrings__Gestion360 = 'Server=localhost;Database=Gestion360;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True'
dotnet run --project Gestion360.Api -- --migrar
dotnet run --project Gestion360.Api -- --crear-admin
dotnet run --project Gestion360.Api
```

Ajusta `Server` a tu instancia. Si configuras Visual Studio mediante `Gestion360.Api/appsettings.Development.json`, la clave es `ConnectionStrings:Gestion360`. La variable de entorno tiene prioridad y se aplica al proceso que la hereda. Comprueba que ambos apuntan al mismo servidor y base. Para crear el esquema desde SSMS puedes ejecutar [Gestion360-Limpia.sql](sql/Gestion360-Limpia.sql) en lugar de `--migrar`. El script instala las nueve migraciones en `Gestion360` y se detiene si encuentra tablas existentes. Para futuras actualizaciones usa `--migrar`.

El comando `--crear-admin` pide el nombre y el correo. Luego solicita la contraseña y su confirmación. Usa entre 8 y 128 caracteres con letras y números. Solo se crean la identidad y sus preferencias. Repite el alta con otro correo para crear otro administrador aislado. El comando se ejecuta en la terminal del servidor. La API no ofrece registro público ni una clave compartida.

Comprueba [salud de la API](http://127.0.0.1:5260/health). Devuelve 200 si EF Core puede conectarse y 503 si falla. En otra terminal inicia el [frontend](frontend/README.md#instalación) e ingresa con tus nuevas credenciales. El asistente permite configurar el negocio, las preferencias y las cuentas iniciales.

### Actualizar una base existente para admitir proveedores sin RUC

Conserva tu conexión actual, haz una copia de seguridad y detén la API antes de actualizar. Desde la raíz del proyecto actualizado, ejecuta `dotnet run --project Gestion360.Api -- --migrar`. Si la conexión está en `appsettings.Development.json`, usa el entorno `Development`. Después reinicia la API y Angular. La migración mantiene los RUC guardados y permite que varios proveedores del mismo titular queden sin número.

Como alternativa, si ya tienes las migraciones hasta `AvisosProgramados`, selecciona la base actual en SSMS y ejecuta [Gestion360-Actualizar-Ruc.sql](sql/Gestion360-Actualizar-Ruc.sql). Ese archivo aplica únicamente la migración `RucOpcional` y la registra en el historial de EF Core. El archivo `Gestion360-Limpia.sql` es exclusivo para instalaciones nuevas.

### Uso con familiares y amigos

Una sola instalación y una sola base de datos permiten varios administradores. Cada persona tiene su propia información. El rol Administrador da acceso al negocio y a las finanzas del titular de esa cuenta. No existe una vista de otros titulares, un negocio compartido ni transferencias entre usuarios. Quien administra SQL Server o los respaldos de la instalación tiene acceso técnico a los datos y debe protegerlos.

1. Con la conexión de la API ya configurada, ejecuta una vez por persona desde la raíz del proyecto. Usa una dirección de correo diferente en cada alta.

   ```powershell
   dotnet run --project Gestion360.Api -- --crear-admin
   ```

   Si usas Compose, ejecuta `docker compose run --rm --no-deps api --crear-admin` con los servicios ya iniciados. No vuelvas a instalar el esquema. Cada alta crea una cuenta independiente con saldos a cero y no modifica las demás.

2. Cada titular inicia sesión con su correo. Si le asignaste una contraseña temporal, pídele que la cambie en **Perfil → Seguridad**. La recuperación por correo requiere SMTP. Para un dispositivo compartido desmarca **Recordarme** y usa **Cerrar sesión** antes de cambiar de titular.

3. Para controlar solo los ingresos y gastos personales, elige **Usar Mi día a día** al entrar y crea la primera cuenta personal en **Cuentas y saldos**. La elección se guarda por usuario. Puedes configurar tu negocio después desde **Configuración del negocio**. También puedes completar el asistente comercial sin RUC.

4. Para entrar desde otros dispositivos usa una dirección HTTPS accesible en tu red privada, con Angular y la API en el mismo origen. `localhost` siempre se refiere al dispositivo que está navegando. No compartas la cadena de conexión ni publiques SQL Server o los servidores de desarrollo. Conserva copias de seguridad de la base y los archivos subidos.

### Si ya usaste la demostración

Cambiar de versión o ejecutar `--migrar` conserva los datos existentes. Para empezar desde cero mantén separada tu base anterior, por ejemplo `Gestion360Final`, y elige una base vacía para la instalación. También puedes crear otro administrador en la misma base para comenzar con un espacio vacío.

Para deshabilitar la cuenta de prueba antigua, apunta la conexión a **la base anterior**, comprueba que no se use para operaciones reales y ejecuta `dotnet run --project Gestion360.Api -- --retirar-demo`. Verifica el servidor y la base que aparecen antes de escribir `RETIRAR`. El comando comprueba el identificador, el correo, el nombre del negocio y el RUC originales. Archiva el acceso y revoca las sesiones de esa cuenta, conservando su historial y los demás administradores. Vuelve a seleccionar la base deseada antes de arrancar la API.

## Docker Compose para desarrollo

El [Dockerfile](Dockerfile) publica la API .NET 10 en una imagen de ASP.NET Core con usuario sin privilegios. [docker-compose.yml](docker-compose.yml) arranca SQL Server 2022 Developer, espera su comprobación de salud, aplica las migraciones, crea el usuario de aplicación y levanta la API en el puerto 5260 de la máquina local. Solo los pasos de inicialización utilizan la cuenta administrativa de SQL Server. El motor queda en la red interna.

Se necesitan Docker con Compose v2, contenedores Linux x86-64, acceso a Microsoft Container Registry y NuGet, y memoria para SQL Server. Usa este entorno con fines de desarrollo y pruebas conforme a la licencia de SQL Server Developer. El servicio SQL declara `ACCEPT_EULA=Y`.

Para una instalación nueva, ejecuta desde el directorio de la solución con Bash y OpenSSL. El bloque crea `.env` solo si todavía no existe. Conserva sus valores mientras utilices los mismos volúmenes.

```bash
if [ ! -e .env ]; then
  (umask 077
   printf 'MSSQL_SA_PASSWORD=Db!%s\nAPP_DB_KEY=%s\nJWT_KEY=%s\n' \
     "$(openssl rand -hex 24)" "$(openssl rand -hex 32)" "$(openssl rand -hex 48)" > .env)
fi
docker compose config --quiet
docker compose up -d --build
docker compose ps -a
docker compose run --rm --no-deps api --crear-admin
docker compose logs -f api
```

Los servicios `migrar` y `permisos` terminan con código 0 tras completar su trabajo. Comprueba [salud](http://127.0.0.1:5260/health) y abre [Scalar](http://127.0.0.1:5260/docs). Ejecuta `docker compose down` para detener los servicios conservando los volúmenes de datos, archivos y registros. La aplicación conserva los usuarios ya existentes.

[.env.example](.env.example) muestra las variables de Compose. Usa una clave hexadecimal de 48 a 96 caracteres en `APP_DB_KEY`. Cambiar esa variable no altera la contraseña de un inicio de sesión ya creado en SQL Server. Para rotarla actualiza también el inicio de sesión. No publiques `.env`. El puerto de la API y los valores de correo y CORS se pasan mediante `API_PORT`, `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASSWORD`, `SMTP_REMITENTE` y `CORS_ORIGEN`.

La imagen local usa Debug de forma predeterminada. Para publicar en Release con una licencia de ImageSharp, proporciona el archivo como secreto de BuildKit fuera del contexto de compilación.

```bash
docker build --secret id=sixlabors,src=/ruta/privada/sixlabors.lic \
  --build-arg CONFIGURATION=Release -t gestion360-api:local .
docker compose up -d --no-build
```

Para producción usa una instancia de SQL Server con licencia apropiada y certificado válido, un origen HTTPS para Angular, secretos independientes, `DOTNET_ENVIRONMENT=Production` y un usuario de migración separado. El Compose de desarrollo confía en el certificado local de SQL Server y usa Development.

## Exportaciones, automatización y registros

### Descargas

Las 50 operaciones `GET /{recurso}/exportar` reciben los filtros y el orden de su consulta original. La descarga recorre todas las páginas en grupos de 100. Los parámetros `page` y `pageSize` de la pantalla no recortan el archivo. Las respuestas incluyen `Content-Disposition: attachment` y el nombre del reporte seguido de la fecha local. El contenido se genera en memoria, por lo que conviene acotar los periodos en volúmenes grandes.

| Solicitud relativa a `/api/v1` | Resultado |
| --- | --- |
| `GET /ventas/exportar?formato=xlsx&estado=Pagada&sortBy=total&sortDir=desc` | Ventas pagadas en el orden indicado |
| `GET /clientes/exportar?formato=csv&search=Lima` | CSV UTF-8 con BOM, comillas escapadas y protección ante fórmulas de texto |
| `GET /reportes/estado-resultados/exportar?formato=pdf&periodo=mes-anterior` | Estado de resultados con QuestPDF |
| `GET /negocio/dashboard/exportar?periodo=ultimos-6-meses` | Resumen de indicadores y hojas por serie |
| `GET /reportes/financiero/exportar?periodo=ultimos-6-meses` | Resultados, comparativo, métodos, márgenes, rendimiento y recomendaciones |
| `GET /personal/reportes/exportar?formato=xlsx` | Ahorro, series mensuales y detalle por categoría |
| `GET /perfil/backup` | Libro de 15 hojas con datos del administrador y registros archivados |

El formato predeterminado es XLSX. ClosedXML incluye título, fecha de generación, encabezado en la fila 4, autofiltro, filas congeladas, anchos ajustados y formatos monetarios y porcentuales. Las columnas sumables de los listados con datos incluyen totales con `SUM`, que Excel muestra como SUMA en español. Las fechas de generación se presentan en Lima y los instantes de los registros se guardan en UTC. Los CSV de varias secciones identifican cada tabla antes de su encabezado.

La copia Excel agrupa entidades relacionadas por hoja. La columna `Entidad` identifica el origen de cada fila. Se incluyen los metadatos y referencias de los adjuntos. Conserva además copias de SQL Server y del volumen de archivos para una recuperación completa. Contraseñas, tokens y códigos de autenticación se excluyen del libro.

### Hangfire y Serilog

Ejecuta `--migrar` antes de iniciar la API con el planificador habilitado. La migración `AvisosProgramados` crea un índice único por usuario y clave de aviso. Hangfire usa la misma conexión y su propio esquema `HangFire`. El usuario de ejecución necesita acceso al esquema para su instalación y mantenimiento. En Development configura `Hangfire__Activo=true` para iniciar el servidor, habilitado por defecto en los demás entornos y en Compose. No se expone un panel administrativo anónimo.

| Horario en America/Lima | Trabajo |
| --- | --- |
| Cada hora en punto | Artículos y materias primas en el mínimo o por debajo, incluidos agotados |
| Todos los días a las 08:00 | Entregas de hoy, deudas de proveedores que vencen en tres días, clientes con saldo vencido, pagos y recordatorios de hoy a tres días, alertas de presupuesto |
| Primer día del mes a las 00:00 | Ejecución de movimientos recurrentes vencidos de negocio y personales |
| Minuto 5 de cada hora | Revisión de fechas intermedias, quincenas y operaciones pendientes por saldo insuficiente |

Cada operación financiera se ejecuta en un ámbito propio con el identificador del administrador y una transacción. La combinación de fecha y origen permite reintentar sin duplicar movimientos. Las alertas respetan preferencias por tipo y se deduplican por día, recurso y tipo de aviso. Los fallos técnicos se registran y Hangfire reintenta hasta tres veces.

Serilog escribe en consola y en `logs/gestion360-*.log`, con rotación diaria o al llegar a 20 MB y retención de 14 archivos. `Logs__Ruta` cambia la carpeta y `Logs__Archivo=false` deshabilita la salida a disco. El registro HTTP incluye ruta, código de respuesta y duración. Mantén los registros y adjuntos fuera del acceso público.

### Pruebas de integración

La suite normal utiliza SQLite en memoria con WebApplicationFactory. Valida también las migraciones con el proveedor SQL Server y ScriptDom, las 50 rutas de exportación en los tres formatos, los ejemplos JSON, la separación por administrador y la ejecución de tareas. Para activar las pruebas nativas de SQL Server 2022 con Testcontainers se necesita Docker operativo con acceso a la imagen de SQL Server y al contenedor auxiliar de Testcontainers.

```bash
dotnet test
GESTION360_TEST_SQLSERVER=1 dotnet test --filter Motor=SqlServer
dotnet list package --vulnerable --include-transitive
```

Las pruebas nativas usan contenedores desechables. Una aplica las migraciones, verifica la carga idempotente de datos de prueba, registra y anula una venta, comprueba el conflicto 409 y exporta el informe financiero. La segunda instala el script SQL limpio y comprueba dos altas independientes, ventas, gastos personales, transferencias y copias de seguridad. Ambas se omiten si la variable está desactivada. [GitHub Actions](.github/workflows/validar.yml) habilita las dos y verifica Angular en cada actualización de `main`. No requiere acceso a una base existente.

## Integración Angular

El archivo [ejemplos/angular/integracion.ts](ejemplos/angular/integracion.ts) contiene un interceptor funcional, el servicio de sesión y ejemplos de formularios, listas y archivos. Está preparado para Angular 20 y RxJS 7. Cambia el valor de `ORIGEN_API` al origen real de la API, sin barra al final. El ejemplo usa `http://127.0.0.1:5260`. Sirve la aplicación web desde `http://localhost:4200` en desarrollo.

Para regenerar el cliente con OpenAPI Generator 7.15.0, ejecuta este comando con la API activa. También puedes pasar a `-i` el archivo OpenAPI incluido en la entrega.

```bash
openapi-generator-cli generate -g typescript-angular \
  -i http://127.0.0.1:5260/swagger/v1/swagger.json \
  -o src/app/cliente --additional-properties=ngVersion=20.0.0
```

Copia el ejemplo a `src/app/integracion.ts` y registra los proveedores en `app.config.ts`. La ruta generada ya contiene el prefijo `/api/v1`.

```typescript
import { ApplicationConfig } from '@angular/core';
import { provideApi } from './cliente/provide-api';
import { proveedoresGestion360 } from './integracion';

export const appConfig: ApplicationConfig = {
  providers: [
    ...proveedoresGestion360,
    provideApi('http://127.0.0.1:5260')
  ]
};
```

- Inicia sesión mediante `Sesiones.entrar(correo, password)`. El interceptor añade Bearer únicamente al origen configurado y excluye las rutas de acceso. Si varias operaciones reciben 401, comparten la misma renovación con `shareReplay`. Se rotan ambos tokens y se reintenta cada solicitud una sola vez. Al fallar la renovación se limpia la sesión. El ejemplo guarda las credenciales en memoria, por lo que recargar la página exige iniciar sesión otra vez.
- Llama a `marcarErrores(error, formulario)` en el manejador de error del formulario. Para un 400, la función coloca `errors.servidor` en cada control y lo marca como tocado. Admite rutas anidadas como `items[0].cantidad` y errores ProblemDetails recibidos como Blob. Ante un 409, vuelve a leer la ficha y conserva la edición local hasta resolver el conflicto.
- Suscríbete a `Catalogo.listar(1, texto)` para obtener la primera página. Reinicia `page` al cambiar criterios, muestra `totalItems` y deshabilita el avance en `totalPages`. La descarga usa la misma búsqueda y orden, `responseType: 'blob'` y el nombre de `Content-Disposition`.
- Usa `Catalogo.subir(id, archivo)` para enviar `FormData` y actualizar una barra con los eventos de progreso. Un valor `null` indica que el tamaño total todavía es desconocido. Deja que el navegador genere el encabezado multipart y usa el transporte XHR de Angular para recibir el progreso.

## Mapa de las 46 vistas de Angular

Las rutas de esta tabla usan `/api/v1`. CRUD agrupa `GET` y `POST` de la colección con `GET`, `PUT` y `DELETE` sobre `/{id}`. Las fichas archivables también tienen `PATCH /{id}/archivar` y `PATCH /{id}/restaurar`. En las vistas de listado e informes se puede añadir `/exportar` al recurso de consulta. Los componentes de formulario pueden compartir las consultas de categorías, cuentas, clientes, proveedores y productos.

| N.º | Vista | Operaciones |
| --- | --- | --- |
| 1 | Inicio y cierre de sesión | `POST /auth/login`, `POST /auth/refresh`, `POST /auth/logout` |
| 2 | Recuperar contraseña | `POST /auth/forgot-password` |
| 3 | Verificación del código | `POST /auth/verify-code` |
| 4 | Nueva contraseña | `POST /auth/reset-password` |
| 5 | Asistente de tres pasos | `GET /negocio/setup-status`, `GET /negocio`, `PUT /negocio`, `POST /negocio/logo` |
| 6 | Selección de espacio | `GET /espacios/resumen`, `PUT /perfil/preferencias` |
| 7 | Perfil y seguridad | `GET /perfil`, `PUT /perfil`, `POST /perfil/avatar`, `PUT /perfil/password`, `PUT /perfil/preferencias`, `GET /perfil/backup` |
| 8 | Centro de notificaciones | `GET /notificaciones`, `PATCH /notificaciones/{id}/leer`, `PATCH /notificaciones/leer-todas`, `DELETE /notificaciones/{id}`, `GET /notificaciones/preferencias`, `PUT /notificaciones/preferencias` |
| 9 | Configuración del negocio | `GET /negocio`, `PUT /negocio`, `POST /negocio/logo`, `GET /archivos/{id}` |
| 10 | Dashboard de negocio | `GET /negocio/dashboard`, `GET /negocio/dashboard/exportar` |
| 11 | Catálogo e importación | `GET /productos`, `GET /productos/plantilla-importacion`, `POST /productos/importar` |
| 12 | Editor y galería del producto | `POST /productos`, `PUT /productos/{id}`, `GET /productos/{id}/imagenes`, `POST /productos/{id}/imagenes`, `PATCH /productos/{id}/imagenes/{imagenId}/principal`, `DELETE /productos/{id}/imagenes/{imagenId}` |
| 13 | Ficha del producto | `GET /productos/{id}`, `GET /inventario/movimientos`, `GET /archivos/{id}` |
| 14 | Categorías de producto | CRUD `/categorias` |
| 15 | Existencias | `GET /inventario/existencias` |
| 16 | Historial y ajustes | `GET /inventario/movimientos`, `POST /inventario/ajustes` |
| 17 | Punto de venta | `GET /pos/productos`, `GET /clientes`, `GET /cuentas`, `POST /ventas` |
| 18 | Historial de ventas | `GET /ventas`, `GET /ventas/exportar` |
| 19 | Detalle y comprobante | `GET /ventas/{id}`, `GET /ventas/{id}/comprobante`, `POST /ventas/{id}/anular` |
| 20 | Tablero de pedidos | `GET /pedidos`, `GET /pedidos/kanban`, `PATCH /pedidos/{id}/estado` |
| 21 | Editor e historial del pedido | CRUD `/pedidos`, `POST /pedidos/{id}/cancelar` |
| 22 | Cuentas por cobrar | `GET /cuentas-por-cobrar`, `POST /cobros` |
| 23 | Devoluciones | CRUD `/devoluciones`, `POST /devoluciones/{id}/aprobar`, `POST /devoluciones/{id}/rechazar` |
| 24 | Clientes | CRUD `/clientes` |
| 25 | Compras y comprobantes | `GET /compras`, `POST /compras`, `GET /compras/{id}`, `POST /compras/{id}/adjunto`, `POST /compras/{id}/anular` |
| 26 | Proveedores | CRUD `/proveedores` |
| 27 | Cuentas por pagar | `GET /cuentas-por-pagar`, `POST /pagos-proveedor` |
| 28 | Materias primas | CRUD `/materias-primas` |
| 29 | Recetas | CRUD `/recetas`, `GET /recetas/{id}/disponibilidad` |
| 30 | Costeo y simulación de precio | `GET /recetas/{id}/costeo`, `GET /recetas/{id}/simular-precio` |
| 31 | Lotes de producción | `GET /lotes`, `GET /lotes/{id}`, `POST /lotes`, `POST /lotes/{id}/terminar` |
| 32 | Caja y arqueo | `GET /caja/resumen`, `GET /caja/movimientos`, `POST /caja/movimientos/{id}/anular`, `POST /caja/cierre`, `GET /caja/cierres` |
| 33 | Ingresos y egresos comerciales | `POST /finanzas/movimientos`, `POST /finanzas/comprobantes`, `PATCH /finanzas/movimientos/{id}/detener-recurrencia` |
| 34 | Categorías financieras | CRUD `/finanzas/categorias` |
| 35 | Reportes financieros | `GET /reportes/estado-resultados`, `GET /reportes/comparativo-mensual`, `GET /reportes/ventas-por-metodo`, `GET /reportes/margen-mensual`, `GET /reportes/financiero/exportar` |
| 36 | Rendimiento y recomendaciones | `GET /reportes/rendimiento-productos`, `GET /reportes/recomendaciones` |
| 37 | Dashboard personal | `GET /personal/dashboard` |
| 38 | Ingresos personales | CRUD `/personal/ingresos`, `GET /cuentas` |
| 39 | Gastos y categorías personales | CRUD `/personal/gastos`, CRUD `/personal/categorias` |
| 40 | Calendario y recordatorios | `GET /personal/calendario`, CRUD `/personal/recordatorios` |
| 41 | Gastos hormiga | CRUD `/personal/gastos-hormiga`, `GET /personal/gastos-hormiga/analisis` |
| 42 | Presupuestos | `GET /personal/presupuestos`, `PUT /personal/presupuestos/{categoriaId}`, `POST /personal/presupuestos/copiar` |
| 43 | Simulador y metas | `POST /personal/simulador`, `GET /personal/metas`, `POST /personal/metas`, `DELETE /personal/metas/{id}` |
| 44 | Reportes personales | `GET /personal/reportes`, `GET /personal/reportes/exportar` |
| 45 | Cuentas y patrimonio | CRUD `/cuentas`, `GET /cuentas/resumen`, `GET /cuentas/{id}/movimientos` |
| 46 | Transferencias entre cuentas | `GET /transferencias`, `GET /transferencias/{id}`, `POST /transferencias` |

## Acceso y configuración

La API publica 248 operaciones en esta fase. Consulta Scalar en `/docs` y el documento de Swashbuckle en `/swagger/v1/swagger.json`. [Gestion360.http](Gestion360.Api/Gestion360.http) incluye ejemplos de las 248 operaciones y del estado de salud. Usa REST Client en VS Code o un cliente compatible con sus variables de respuesta. Ejecuta primero la solicitud llamada `login` y después la lectura correspondiente a cada edición.

### Sesiones y recuperación

- `POST /api/v1/auth/login` recibe `correo` y `password`. Entrega `accessToken`, `expiraEn`, `refreshToken` y `refreshExpiraEn`. Usa el encabezado `Authorization: Bearer <accessToken>` en las rutas privadas.
- Cada JWT dura 15 minutos. Cuando corresponda renovar, envía el último `refreshToken` a `POST /api/v1/auth/refresh`. El nuevo refresh dura 7 días. Reemplaza ambos tokens juntos y comparte una sola petición de renovación entre las peticiones simultáneas de Angular. Usar de nuevo el token anterior revoca la familia completa.
- Envía el refresh vigente a `POST /api/v1/auth/logout`. Cada petición protegida verifica la sesión en la base. Al cerrar sesión, el JWT correspondiente deja de funcionar. Al cambiar la contraseña se revocan todas las sesiones.
- El inicio de sesión admite cinco intentos por combinación de correo e IP cada 15 minutos. Para redes compartidas hay además un máximo de 30 solicitudes de inicio por IP en ese intervalo. Cada ruta de recuperación conserva su límite de cinco solicitudes por IP en 15 minutos. Los límites de red se aplican por instancia. El quinto fallo de contraseña bloquea la cuenta por 15 minutos. El error incluye `intentosRestantes`. El límite por IP responde 429 con `Retry-After`. En despliegues con proxy inverso, configura el reenvío de la IP exclusivamente desde proxies de confianza.
- Solicita el código con `POST /api/v1/auth/forgot-password`. Con SMTP disponible, devuelve 202 tanto si existe el correo como si no. La aplicación envía seis dígitos por MailKit. Cada solicitud sustituye el código anterior y cada código permite cinco intentos.
- Envía `correo` y `codigo` como cadenas a `POST /api/v1/auth/verify-code`. Usa el `tokenRestablecimiento` resultante una sola vez en `POST /api/v1/auth/reset-password` junto con `correo` y `nuevaPassword`. El plazo total desde la solicitud inicial es de diez minutos. La contraseña admite entre 8 y 128 caracteres e incluye letras y números.
- La segunda migración, `RecuperacionSegura`, agrega la huella del permiso de restablecimiento. Si partes de la fase 1, ejecuta de nuevo `--migrar`. Conserva las cuentas existentes.

### Perfil, negocio y notificaciones

Para editar perfil, negocio o preferencias devuelve el `rowVersion` en Base64 de la última lectura. El perfil y sus preferencias tienen versiones distintas. Tanto `/perfil/preferencias` como `/notificaciones/preferencias` modifican la misma fila. Tras una edición, utiliza la nueva versión. Si recibes un 409, recupera los cambios y pide al usuario que resuelva el conflicto. Los errores 400 contienen un objeto `errors` cuyas claves en camelCase coinciden con los controles del formulario.

Consulta `GET /api/v1/negocio/setup-status`. El asistente envía `PUT /api/v1/negocio` con el nombre y `pasoCompletado` de 1 a 3, en orden. El primer guardado de un negocio nuevo admite omitir la versión. Los siguientes requieren la versión devuelta. Los pasos pueden completar los datos comerciales, los parámetros de inventario y las preferencias de ventas. Puedes finalizar sin RUC. Si lo indicas, usa once dígitos. Al editar el negocio o un proveedor, omitir `ruc` conserva el valor anterior y enviar `null` o una cadena vacía lo retira. `GET /api/v1/espacios/resumen` informa saldos y actividad del mes de Lima, excluyendo transferencias de los ingresos y gastos personales.

Los listados de avisos y galería aceptan `page`, `pageSize` entre 1 y 100, `search`, `sortBy` y `sortDir`. Devuelven `items`, `page`, `pageSize`, `totalItems` y `totalPages`. Para avisos, filtra con `noLeidas=true` y `espacio=Negocio` o `Personal`. Para imágenes, busca por nombre original y ordena por `principal` o `createdAt`.

### Archivos privados

Configura `@foto` con la ruta de un PNG, JPEG o WebP y `@producto` con el Id de un producto propio en el archivo HTTP. Para consultar tus productos desde SQL Server reemplaza el correo y, ejecuta lo siguiente.

```sql
SELECT p.Id, p.Sku, p.Nombre
FROM Producto p JOIN Usuario u ON u.Id = p.UserId
WHERE u.Correo = 'admin@example.com';
```

Las subidas de avatar, logo y productos aceptan `multipart/form-data` en el campo `archivo`, con un máximo de 5 MiB, 24 megapíxeles y 12 000 píxeles por lado. ImageSharp identifica el contenido, corrige la orientación y descarta metadatos. El avatar se recorta a 600 × 600. El logo conserva su proporción. La galería genera un original de hasta 1600 px, una mediana de hasta 600 px y una miniatura cuadrada de 150 px.

En Angular, deja que el navegador construya el límite multipart y solicita las imágenes como `Blob` con el interceptor JWT.

```typescript
const datos = new FormData();
datos.append('archivo', archivo);
const subida = http.post('/api/v1/perfil/avatar', datos, {
  observe: 'events', reportProgress: true
});
const descarga = http.get(urlPrivada, { responseType: 'blob' });
```

El progreso de subida requiere el transporte XHR de Angular. Tras reemplazar un avatar o logo vuelve a consultar el perfil o negocio para obtener su nueva versión. El almacenamiento local usa claves aleatorias por administrador. Evita publicar `wwwroot/uploads` desde un servidor estático o proxy. Solo la ruta autenticada `/api/v1/archivos/{id}` entrega el contenido. Para incorporar Azure Blob Storage, implementa `IFileStorage` y sustituye su registro en `Servicios.cs`. El archivado de imágenes conserva el historial y deshabilita sus descargas.

## Operaciones comerciales de la fase 3

La actualización de una base existente requiere `dotnet run --project Gestion360.Api -- --migrar`. La migración `DocumentosComerciales` conserva nombres y la política de IGV en las nuevas ventas. `CreditoDevolucion` registra el importe de la nota de crédito aplicado a la deuda.

| Vista | Rutas relativas a `/api/v1` |
| --- | --- |
| Dashboard | `GET /negocio/dashboard` |
| Productos y ficha | `GET /productos`, `POST /productos`, `GET /productos/{id}`, `PUT /productos/{id}` |
| Carga por Excel | `GET /productos/plantilla-importacion`, `POST /productos/importar` |
| Categorías | `GET /categorias`, `POST /categorias`, `GET /categorias/{id}`, `PUT /categorias/{id}` |
| Inventario | `GET /inventario/existencias`, `GET /inventario/movimientos`, `POST /inventario/ajustes` |
| Punto de venta | `GET /pos/productos`, `POST /ventas` |
| Ventas | `GET /ventas`, `GET /ventas/{id}`, `POST /ventas/{id}/anular`, `GET /ventas/{id}/comprobante` |
| Pedidos y tablero | `GET /pedidos`, `POST /pedidos`, `GET /pedidos/{id}`, `PUT /pedidos/{id}`, `GET /pedidos/kanban`, `PATCH /pedidos/{id}/estado`, `POST /pedidos/{id}/cancelar` |
| Cobranza | `GET /cuentas-por-cobrar`, `POST /cobros` |
| Devoluciones | `GET /devoluciones`, `POST /devoluciones`, `GET /devoluciones/{id}`, `PUT /devoluciones/{id}`, `POST /devoluciones/{id}/aprobar`, `POST /devoluciones/{id}/rechazar` |
| Clientes | `GET /clientes`, `POST /clientes`, `GET /clientes/{id}`, `PUT /clientes/{id}` |

Productos, categorías, clientes, pedidos y devoluciones también admiten `PATCH /{id}/archivar`, `PATCH /{id}/restaurar` y `DELETE /{id}` lógico. Para consultar archivados usa `estado=Archivado` en los catálogos y `archivados=true` en pedidos y devoluciones, cuyo estado es comercial. Las ediciones PUT requieren la última `rowVersion`. En ajustes, cobros, cambios de estado y aprobaciones, puedes enviar esa versión para detectar una vista obsoleta. EF comprueba además la versión al persistir los cambios concurrentes.

### Probar las operaciones

En [Gestion360.http](Gestion360.Api/Gestion360.http) define `GESTION360_CORREO` y `GESTION360_CLAVE` en el entorno del cliente REST, inicia sesión y ejecuta `cuentasNegocio` para obtener la primera cuenta comercial activa. Crea una desde el frontend si todavía no la tienes. Luego crea categoría, cliente y producto. Las solicitudes de anulación y devolución son alternativas. Prueba la aprobación y el rechazo con solicitudes distintas. Para el Excel, guarda la plantilla, completa los datos y asigna el archivo a `@libro`.

- El SKU se normaliza a mayúsculas y queda reservado al archivar. El stock inicial es la apertura. Los cambios posteriores se registran mediante movimientos firmados con su documento de origen. Una disminución nunca puede dejar stock negativo.
- El XLSX admite hasta 1000 productos y 5 MiB. Conserva la hoja Productos y las cabeceras. La hoja Referencias enumera las categorías y los RUC de proveedores activos que tienen número. Puedes dejar vacía la celda «RUC proveedor» y elegir al proveedor después al editar el producto. Usa celdas numéricas y evita fórmulas. Una fila inválida impide la importación completa.
- El POS toma el precio del catálogo. Los importes enviados tienen hasta dos decimales. El descuento se prorratea entre líneas, y el IGV se separa del precio o se añade según la configuración. Solo se entrega vuelto en efectivo. El PDF es un comprobante interno sin validez fiscal ante SUNAT.
- Una venta parcial exige cliente y crédito habilitado. El plazo predeterminado es de 30 días. Un cobro usa `documento` con valor `Venta` o `Pedido`, `documentoId`, `cuentaId`, `metodo` y `monto`. Los abonos y las reversiones afectan la cuenta del negocio en una transacción.
- Los pedidos avanzan de Pendiente a EnPreparacion, Listo y Entregado. Solo se editan mientras están pendientes. No reservan unidades. Al entregar se comprueba y descuenta el stock, se genera una venta con los precios acordados y se traslada la deuda sin volver a cobrar los anticipos. Cancelar antes de la entrega deja una devolución pendiente por todos los pagos.
- El reembolso descuenta la cuenta elegida o la única cuenta de cobro original. Un cambio entrega otra unidad del mismo SKU por cada unidad reclamada. El reingreso es independiente. La nota de crédito cubre primero el saldo de la venta y conserva como `creditoDisponible` el remanente a favor del cliente. En esta fase no hay canje del remanente en otra venta. Las devoluciones aprobadas siguen contando al archivarse.

### Fechas e indicadores

Usa `desde` y `hasta` con días inclusivos en Lima en formato `yyyy-MM-dd`, o bien `periodo` con `mes-actual`, `mes-anterior`, `ultimos-3-meses`, `ultimos-6-meses` o `anio`. Los listados sin filtro de fecha incluyen el historial. El dashboard usa el mes actual de forma predeterminada. Las columnas del Kanban se paginan independientemente. Los conteos, importes y resúmenes se calculan antes de paginar.

El dashboard compara meses calendario completos o rangos de la misma duración. Una variación porcentual sin base anterior se devuelve como `null` cuando hay un valor nuevo. La ganancia usa la misma fórmula que el estado de resultados e incluye otros ingresos y devoluciones aprobadas. Las compras de inventario y los pagos al proveedor se muestran en el flujo de caja, para evitar descontar dos veces el costo del inventario vendido. Se excluyen las transferencias internas y los movimientos anulados. La inversión histórica reconstruye unidades con los movimientos y usa el costo de catálogo vigente. La rotación usa las unidades vendidas en 30 días y la lista sin movimiento incluye existencias con menos de diez ventas durante ese intervalo.

## Compras y producción de la fase 4

Ejecuta `--migrar` sobre una base de la fase 3 antes de iniciar la API actualizada. La migración `ComprasProduccion` amplía los ajustes de inventario para admitir cantidades decimales y materias primas. En compras y lotes anteriores recupera los nombres y el producto desde los catálogos del mismo administrador. Si falta el desglose histórico del costo de un lote, devuelve los componentes desconocidos como `null` y conserva el total registrado. La migración de retorno se detiene si existen ajustes que el esquema anterior no puede representar.

Las rutas usan el prefijo `/api/v1`. Los listados incluyen paginación, búsqueda y orden. Usa `estado=Archivado` para ver registros retirados de los catálogos. Las actualizaciones de los catálogos requieren la última `rowVersion` y los cambios concurrentes devuelven 409.

| Vista | Operaciones principales | Filtros específicos |
| --- | --- | --- |
| Compras | `GET` y `POST /compras`, `GET /compras/{id}`, `POST /compras/{id}/adjunto`, `POST /compras/{id}/anular` | `proveedorId`, `condicion`, `estado`, fecha de compra |
| Proveedores | `GET` y `POST /proveedores`, `GET` y `PUT /proveedores/{id}` | `estado`, búsqueda por razón social, RUC o contacto |
| Cuentas por pagar | `GET /cuentas-por-pagar`, `POST /pagos-proveedor` | `proveedorId`, `estado`, fecha de vencimiento |
| Materias primas | `GET` y `POST /materias-primas`, `GET` y `PUT /materias-primas/{id}` | `proveedorId`, `unidad`, `bajoMinimo`, `estado` |
| Recetas | `GET` y `POST /recetas`, `GET` y `PUT /recetas/{id}` | `productoId`, `estado` |
| Costeo y disponibilidad | `GET /recetas/{id}/costeo`, `GET /recetas/{id}/simular-precio?precio=39.90`, `GET /recetas/{id}/disponibilidad?lotes=2` | Precio en soles y número de lotes |
| Producción | `GET` y `POST /lotes`, `GET /lotes/{id}`, `POST /lotes/{id}/terminar` | `recetaId`, `productoId`, `estado`, fecha de inicio |

Proveedores, materias primas y recetas admiten además `PATCH /{id}/archivar`, `PATCH /{id}/restaurar` y `DELETE /{id}` lógico. La API impide archivar proveedores con deuda, materias primas de recetas vigentes y recetas o productos con lotes en proceso.

### Compras, pagos y comprobantes

En [Gestion360.http](Gestion360.Api/Gestion360.http), usa primero `login`, `cuentasNegocio`, `altaCategoria` y `altaProducto`. Mantén activos el producto y la categoría durante el ejemplo. El bloque Abastecimiento crea un proveedor, una materia prima, una compra mixta, un abono, una receta y un lote. Los identificadores de los ejemplos de Scalar son ilustrativos. Sustitúyelos por los de tu sesión.

- Puedes registrar varios proveedores sin RUC. Si indicas un RUC, debe tener 11 dígitos y ser único entre los proveedores del administrador, incluidos los archivados. El comprobante es único por proveedor y administrador, incluso tras una anulación. Cada compra admite de 1 a 200 líneas. Indica `tipo`, uno de `productoId` o `materiaPrimaId`, `cantidad` y `costoUnitario`. Agrupa las unidades de un artículo en una línea. Los productos y los insumos `und` admiten unidades enteras. Las medidas `kg`, `g`, `l` y `m` admiten dos decimales.
- El importe de cada línea se redondea a céntimos antes de sumar. La compra incorpora las existencias y registra el costo de entrada en el movimiento. El costo de referencia del catálogo se edita de forma independiente. Los cambios de `stock` mediante PUT de materia prima crean un ajuste por conteo físico. Omitir `stock` conserva las existencias actuales.
- `Contado` exige una cuenta activa del negocio con fondos. Para `Credito15` y `Credito30`, omite `cuentaId`. La deuda vence a los 15 o 30 días calendario de la compra y pasa a `Vencida` a las 00:00 del día siguiente en Lima. Los indicadores suman saldo pendiente, vencido, vencimientos desde hoy hasta el sexto día siguiente y abonos vigentes del mes para todo el filtro.
- Un abono recibe `cuentaPorPagarId`, `cuentaId`, `monto` y, de forma opcional, `rowVersion` de la deuda. El saldo llega a cero en el último pago. Al anular la compra se retira el stock y se revierten el pago al contado o todos los abonos en sus cuentas originales. Si falta stock o una cuenta ya no está activa, se cancela toda la transacción. Los movimientos y abonos originales quedan disponibles para auditoría.
- Para el comprobante usa un formulario multipart con el campo `archivo` de hasta 5 MiB. PdfPig verifica que el PDF se pueda abrir, contenga páginas y esté sin cifrar. Las imágenes PNG, JPEG y WebP se convierten a WebP con un lado máximo de 1600 píxeles. Al sustituir el adjunto se archiva el registro previo. Descarga el nuevo archivo con el JWT en `GET /api/v1/archivos/{adjuntoId}`.

### Costos y lotes

La receta define `productoId`, `rendimiento`, `insumos`, `manoObra` y `costosIndirectos` por lote. El costo total suma materiales, mano de obra y costos indirectos. El costo unitario usa el rendimiento planificado. El margen es la ganancia del lote dividida entre el valor de venta del lote, en porcentaje de 0 a 100 para ganancias positivas. La simulación también admite pérdidas y conserva el precio registrado. La disponibilidad devuelve `maximoLotes` y, para cada insumo, la cantidad necesaria, existencias y faltante.

- Si se conocen las unidades reales, incluye `unidadesObtenidas` al crear el lote. En una sola transacción se descuentan los insumos, se registra la entrada y el lote queda `Terminado`.
- Si se omite el resultado, se consumen los insumos y el lote queda `EnProceso`. Al terminar, envía `unidadesObtenidas`, `desperdicio` en unidades falladas y `motivo` cuando haya pérdidas o producción nula. Puedes incluir `rowVersion`. El cierre se admite una sola vez. Un lote con cero unidades queda cerrado sin dar entrada al inventario.
- El producto final, las unidades planificadas y los costos quedan fijados al abrir el lote. Una edición posterior de la receta solo afecta a los próximos lotes. El rendimiento real compara unidades obtenidas con planificadas. El costo real unitario se calcula sobre unidades buenas y queda en `null` cuando no se obtuvo ninguna.

## Finanzas, cuentas y transferencias de la fase 5

Ejecuta `--migrar` para incorporar la migración `FinanzasYCaja`. Se añade la fecha de anulación de transferencias y se crean índices de búsqueda y restricciones de unicidad por administrador. Para una transferencia se permite un asiento por cada tipo de movimiento. Cada movimiento admite una sola reversión y una sola ejecución recurrente por vencimiento.

Las rutas siguientes usan `/api/v1`. Los listados admiten `page`, `pageSize`, `search`, `sortBy` y `sortDir`. Los intervalos aceptan `periodo` o un rango inclusivo de fechas locales con `desde` y `hasta`. Para las altas se recomienda enviar `fecha` ISO 8601 con zona u omitirla para usar el instante actual. Los asientos de caja y las transferencias se registran al momento y rechazan fechas futuras.

| Vista | Operaciones | Filtros y datos relevantes |
| --- | --- | --- |
| Cuentas | `GET` y `POST /cuentas`, `GET` y `PUT /cuentas/{id}`, `GET /cuentas/resumen` | `espacio`, `tipo`, `estado` y patrimonio consolidado |
| Extracto de cuenta | `GET /cuentas/{id}/movimientos` | Historial de ambos espacios, también para cuentas archivadas |
| Transferencias | `GET` y `POST /transferencias`, `GET /transferencias/{id}` | `cuentaId`, `cuentaOrigenId`, `cuentaDestinoId`, `espacio`, `tipo`, `anulada` y fechas |
| Caja | `GET /caja/movimientos`, `GET /caja/resumen`, `POST /caja/movimientos/{id}/anular` | `cuentaId` y fechas. El detalle admite también `tipo`, `categoriaId`, `origen`, `estado` y `recurrente` |
| Arqueo | `POST /caja/cierre`, `GET /caja/cierres` | Cuenta, periodo, importe esperado, contado y diferencia |
| Ingresos y egresos | `POST /finanzas/comprobantes`, `POST /finanzas/movimientos`, `PATCH /finanzas/movimientos/{id}/detener-recurrencia` | Adjunto privado opcional, cuenta del negocio y categoría del mismo tipo |
| Categorías financieras | `GET` y `POST /finanzas/categorias`, `GET` y `PUT /finanzas/categorias/{id}` | `tipo`, `estado`, acumulado mensual y participación |
| Resultados | `GET /reportes/estado-resultados`, `GET /reportes/comparativo-mensual` | Ganancias, costo de ventas, egresos e ingresos adicionales |
| Métodos y márgenes | `GET /reportes/ventas-por-metodo`, `GET /reportes/margen-mensual` | Ventas facturadas, cobros reales y márgenes porcentuales |
| Rendimiento | `GET /reportes/rendimiento-productos`, `GET /reportes/recomendaciones` | `categoriaId`, `productoId`, `clasificacion` y fechas. Las recomendaciones admiten `accion` |

### Cuentas y caja

Las cuentas y categorías admiten `PATCH /{id}/archivar`, `PATCH /{id}/restaurar` y borrado lógico con `DELETE /{id}`. La última versión del registro es obligatoria en PUT. El saldo de apertura y el espacio permanecen fijos. Una cuenta con saldo distinto de cero no se puede archivar. Antes de desactivar o archivar una cuenta o categoría, detén sus recurrencias. El patrimonio incluye el dinero de las cuentas inactivas. Los registros históricos conservan las referencias a cuentas y categorías archivadas.

Una transferencia debita el origen y acredita el destino sin modificar el patrimonio total. Cuando las dos cuentas pertenecen al mismo espacio se registra como `Interna`. De Negocio a Personal se identifica como `RetiroPropietario` y en sentido inverso como `AportePropietario`. Opcionalmente envía `rowVersionOrigen` y `rowVersionDestino` para detectar saldos desactualizados.

El resumen de caja abarca las cuentas de Negocio y por defecto el mes actual de Lima. Cada día con actividad muestra el flujo neto y el saldo al cierre. La conciliación suma al saldo inicial los ingresos y transferencias recibidas, resta egresos y transferencias enviadas y añade los ajustes de anulación con su signo. Si un asiento y su reversión caen en fechas distintas, los ajustes conservan el efecto real de cada día. El saldo resultante de un movimiento corresponde al momento en que se registró. El resumen ordena por la fecha de la operación. El arqueo guarda la diferencia entre lo contado y lo esperado sin modificar la cuenta. El cierre admite la `rowVersion` de la cuenta.

Los movimientos pueden estar `Vigente`, `Anulado` o ser una `Reversion`. Una anulación conserva el original y genera el asiento opuesto. Anular una transferencia desde caja revierte ambos lados o cancela toda la transacción si el destino ya no dispone del dinero. Anular un abono a proveedor reabre la deuda. Las ventas, pedidos, compras y devoluciones se gestionan desde su documento de origen. Intentar revertir solo el movimiento asociado devuelve 409.

### Categorías, adjuntos y recurrencia

La participación mide el peso de cada categoría sobre el total clasificado del mismo tipo durante el mes de Lima, antes de paginar. Los cobros, compras y reembolsos usan las categorías activas `Ventas y anticipos`, `Compras` y `Devoluciones` cuando existen. La categoría debe corresponder al tipo de movimiento y conserva ese tipo cuando ya tiene historial.

Para registrar un comprobante, sube el campo multipart `archivo` con una foto o PDF de hasta 5 MiB y envía el `id` obtenido como `comprobanteId` del movimiento. Las descargas usan `GET /archivos/{id}` con JWT. Un ingreso o egreso recurrente se registra una vez y guarda su próximo vencimiento mensual. La fecha se calcula a partir del día de inicio en Lima, con ajuste al último día en meses cortos. Detener una recurrencia conserva el historial. El comando transaccional `EjecutarRecurrencia` comprueba el vencimiento y evita aplicar dos veces el mismo cargo. Hangfire ejecuta los vencimientos de los movimientos activos.

### Interpretación de reportes

- El estado de resultados es un informe de gestión en PEN. Usa los importes de venta con IGV, después de descuentos. Muestra el IGV facturado por separado. Resta reembolsos de ventas y notas de crédito en la fecha de aprobación. Un reingreso revierte el costo histórico de la unidad y un cambio incorpora el costo del reemplazo.
- La ganancia bruta equivale a ventas netas menos costo de ventas. La ganancia neta suma otros ingresos y resta gastos operativos. Las compras, abonos, anticipos, cobros y transferencias se concilian en caja y no se cuentan otra vez al calcular la utilidad. El margen divide la ganancia entre ventas netas positivas y se expresa de 0 a 100 para una ganancia entre cero y el importe de venta. Puede ser negativo por pérdidas o superar el 100 % por otros ingresos. Con ventas netas nulas o negativas se devuelve 0.
- El comparativo y el margen mensual incluyen por defecto los últimos seis meses, incluso meses sin actividad. Los demás informes usan el mes actual. El reporte por método separa el monto facturado según el método de la venta de los cobros reales según su propio método y fecha.
- La rotación divide las unidades netas vendidas entre las existencias medias de apertura y cierre. Si el denominador es cero se devuelve `null`. El gráfico `margenVsUnidades` contiene todos los productos del filtro. La clasificación ABC ordena por ventas netas positivas y usa la participación acumulada antes de cada artículo. A cubre hasta el 70 %, B hasta el 90 % y C el resto, incluidos los artículos sin venta positiva. La clase se calcula antes de buscar o paginar.
- Las recomendaciones miran los treinta días anteriores al cierre del periodo o al instante actual. `Reponer` requiere demanda y stock en el mínimo o con cobertura de hasta siete días. `Liquidar` identifica menos de diez ventas y existencias por encima del mínimo y la demanda de treinta días. Las recomendaciones no modifican el stock.

Para probar el bloque Finanzas de [Gestion360.http](Gestion360.Api/Gestion360.http), ejecuta primero `login` y `cuentasNegocio`. La secuencia abre una cuenta, registra un ingreso recurrente, hace el arqueo y detiene la recurrencia. El retiro de ejemplo mueve S/ 25 desde la cuenta comercial con saldo disponible a una cuenta personal. Las últimas solicitudes revierten el ingreso y archivan los registros de prueba. Los identificadores de Scalar son ilustrativos.

## Mi día a día de la fase 6

Para actualizar una instalación, ejecuta `dotnet run --project Gestion360.Api -- --migrar` con la conexión configurada. La migración `FinanzasPersonales` relaciona los pagos de cada serie mediante `OrigenId`. Los índices únicos por administrador impiden duplicar el vencimiento de una serie o mantener dos asientos vigentes del mismo registro. La actualización conserva los datos existentes.

Las siguientes rutas llevan el prefijo `/api/v1/personal` y requieren un JWT. En la tabla, CRUD incluye `GET` y `POST` de la colección, además de `GET`, `PUT` y `DELETE` del elemento `/{id}`. Los recursos CRUD y las metas admiten `PATCH /{id}/archivar` y `PATCH /{id}/restaurar`. Un `DELETE` equivale a archivar. Envía la última `rowVersion` al editar. Si recibes 409 por una versión antigua, vuelve a consultar el registro.

| Vista | Operaciones | Filtros y datos relevantes |
| --- | --- | --- |
| Resumen personal | `GET /dashboard` | Periodo, balance real, avance de la meta activa más reciente, próximos pagos a 30 días, categorías, fuentes, seis meses y sugerencias |
| Ingresos | CRUD `/ingresos` | Fechas, `cuentaId`, `categoriaId`, `tipo`, `frecuencia`, `estado` |
| Gastos | CRUD `/gastos` | Mismos filtros que ingresos. La categoría de gasto es obligatoria |
| Categorías | CRUD `/categorias` | `tipo=Gasto` o `Ingreso`, `estado`, texto e ícono |
| Calendario | `GET /calendario`, CRUD `/recordatorios` | `anio` y `mes` del calendario. Los recordatorios se buscan por fechas, estado, frecuencia y `completado` |
| Gastos hormiga | CRUD `/gastos-hormiga`, `GET /gastos-hormiga/analisis` | `anio` y `mes`, coste mensual, anual, proporción del gasto y variación frente al mes anterior. El listado admite `categoriaId` y `estado` |
| Presupuestos | `GET /presupuestos`, `PUT /presupuestos/{categoriaId}`, `POST /presupuestos/copiar` | Mes, año, categoría, alerta, consumo y límite diario |
| Simulador y metas | `POST /simulador`, `POST /metas`, `GET /metas` | Reducciones del mes, objetivo en soles, plazo y serie de ahorro |
| Reportes | `GET /reportes` | Periodo, ahorro acumulado, mejor mes con actividad, gasto promedio, tasa de ahorro y comparación por categoría |

El mes y el año predeterminados son los actuales de Lima. Los listados aceptan la paginación común. Dashboard y reportes admiten `periodo` o fechas locales inclusivas con `desde` y `hasta`. El dashboard usa por defecto el mes actual y los reportes, los últimos seis meses. Los presupuestos, las metas mensuales y los gastos hormiga se contabilizan por meses completos aun cuando se filtran días concretos. El saldo de las cuentas y los próximos pagos se consultan al instante actual.

### Registro y calendario

- Usa una cuenta activa de `Personal`. Las transferencias entre espacios cambian los saldos y quedan fuera de los ingresos y gastos empleados para calcular ahorro. Los gastos hormiga estiman una parte del consumo registrado. Introducirlos en el análisis evita un segundo cargo a la cuenta.
- Envía `fecha` en ISO 8601 con zona. Al crear sin fecha, `diaPago` o `diaCobro` selecciona la medianoche de ese día en el mes actual de Lima. Sin día ni fecha se usa la hora actual. Los pagos futuros quedan previstos hasta que se ejecutan. Los recordatorios son informativos y quedan excluidos de los totales.
- Las frecuencias `Mensual` y `Quincenal` generan vencimientos. La quincena programa dos días separados por quince días dentro del mes. Si el día supera la duración del mes, se usa su último día y se recupera el día configurado cuando vuelve a existir. `Unica` y `PorProyecto` registran una sola operación. Por defecto un gasto fijo con día de pago es mensual. Los demás gastos y los ingresos usan `Unica` al omitir la frecuencia.
- El calendario suma movimientos registrados y previstos. Resta `ingresosPrevistos` y `gastosPrevistos` para conciliarlo con el dashboard. El comando transaccional `EjecutarPagoPersonal` procesa una fecha una sola vez. Hangfire ejecuta los vencimientos cuando está habilitado.
- Al corregir el importe o la cuenta se conserva la anulación y el nuevo movimiento en la misma transacción. Archivar revierte el asiento de esa ficha y detiene sus vencimientos futuros. Los pagos ya generados conservan su historial propio. Restaurar repone el asiento si ya venció. Una reversión que deja saldo insuficiente se rechaza. El estado `Inactivo` suspende la programación y conserva el importe ya contabilizado.

### Presupuesto y simulación

Guarda un límite con `{"anio":2026,"mes":12,"monto":500}`. El primer guardado crea el registro y las modificaciones requieren la versión devuelta en la fila. A partir del 85 % aparece `Advertencia`, al llegar al 100 % aparece `Agotado` y por encima aparece `Excedido`. Un límite ausente muestra `SinPresupuesto`. El resumen incluye el gasto sin límite en `sinPresupuestar`. El disponible diario se redondea hacia abajo a céntimos e incluye hoy. Vale cero en meses terminados o si no queda saldo. La copia al mes siguiente omite categorías inactivas y respeta los límites existentes salvo que se envíe `sobrescribir: true`.

El simulador toma los gastos hormiga activos de un solo mes. Se puede omitir la reducción general o reemplazarla para gastos concretos. El ejemplo aplica el 50 % al gasto seleccionado y el 10 % al resto. Sustituye el identificador por uno de `GET /gastos-hormiga`.

```json
{
  "reduccionGeneral": 10,
  "reducciones": [
    { "gastoHormigaId": "8e72f93a-d7c5-4c06-a46d-2aec67c8e15c", "porcentaje": 50 }
  ],
  "meta": 1200,
  "horizonteMeses": 12
}
```

El ahorro se redondea a céntimos por gasto. `mesesParaMeta` usa solo la reducción y `mesesConAhorroActual` añade los ingresos menos los gastos reales del mes, incluido cualquier déficit. Con un aporte mensual nulo o negativo, el plazo correspondiente vale `null`. El horizonte de 1 a 1200 meses controla la longitud de la serie. Simular no modifica cuentas ni crea metas. Para guardar una, envía `{"nombre":"Fondo de emergencia","monto":1200,"horizonteMeses":12}` a `POST /metas`. Si omites `ahorroMensualObjetivo`, se calcula dividiendo el monto por el plazo y redondeando hacia arriba al céntimo.

En [Gestion360.http](Gestion360.Api/Gestion360.http), ejecuta `login` y `cuentasPersonales` antes del bloque Mi día a día. Usa una base de desarrollo. El ejemplo copia los presupuestos de las categorías activas al mes siguiente y termina archivando sus registros de prueba. Las copias de los presupuestos se conservan.

## Estructura y decisiones

| Proyecto | Responsabilidad |
| --- | --- |
| Gestion360.Domain | Entidades, enumeraciones y operaciones de stock y saldo. No depende de EF Core. |
| Gestion360.Application | Identidad del administrador actual, registro de MediatR, validación de solicitudes con FluentValidation y mapeo con Mapster. |
| Gestion360.Infrastructure | `GestionDbContext`, configuración Fluent API, fábrica de diseño, migraciones y alta de administradores. |
| Gestion360.Api | ASP.NET Core, registro de Controllers, JSON camelCase, enums como texto, CORS, estado de salud y comandos de inicialización. |
| Gestion360.Tests | Pruebas xUnit con FluentAssertions, SQLite en memoria y validación del SQL generado con ScriptDom y pruebas SQL Server mediante Testcontainers. |

- Cada administrador se identifica por `Usuario.Id`. Las otras 40 tablas llevan `UserId`. Las claves foráneas incluyen el propietario, y las cuentas operativas incluyen además el espacio. Una transferencia referencia dos cuentas del mismo propietario.
- El contexto sin identidad no devuelve registros del negocio ni permite guardar cambios. El identificador procede del principal autenticado o de una ejecución interna con identidad explícita. Las consultas ordinarias usan los filtros de EF Core. Para recuperar archivados usa solo `IgnoreQueryFilters(["ArchivoLogico"])`, conservando el filtro `Usuario`.
- `SaveChanges` y `SaveChangesAsync` aplican auditoría y convierten eliminaciones rastreadas en archivado. Evita `ExecuteDelete`, escrituras masivas sin seguimiento y SQL directo en los casos de uso, porque eluden estas reglas. `Estado` representa la vigencia del registro y `Situacion` conserva el estado del documento.
- SQL Server genera `rowversion`. Las fechas de eventos deben llegar en UTC y se recuperan como UTC. Los meses contables se calculan en `America/Lima`. Los importes se almacenan como `decimal(18,2)`.
- Las cantidades del historial de inventario llevan signo. En caja, el monto es positivo y el tipo indica ingreso o egreso. Las existencias y saldos iniciales constituyen el punto de partida de la conciliación.
- Cuando el precio incluye IGV, el total ya contiene el impuesto. La base se obtiene dividiendo el total descontado por 1,18, redondeando a dos decimales. La diferencia es el impuesto. Los cobros conservan la cuenta y el método por documento.
- El escenario incluye 8 categorías, 12 clientes, 6 proveedores, 5 materias primas, 4 recetas, 4 lotes, 10 compras, pagos y devoluciones, además del catálogo y las ventas. Incluye seis meses de finanzas personales contando el mes en curso. Los gastos hormiga desglosan consumos ya contemplados en los gastos.

## Esquema entidad-relación

Las relaciones de propiedad con `Usuario` se muestran solo para las raíces principales. Se omiten las columnas comunes de auditoría y versión. Los bloques comparten entidades para hacer legibles las relaciones entre módulos.

### Acceso y archivos

```mermaid
erDiagram
    Usuario ||--o| Negocio : administra
    Usuario ||--o| Preferencias : configura
    Usuario ||--o{ Notificacion : recibe
    Usuario ||--o{ RefreshToken : inicia
    RefreshToken o|--o{ RefreshToken : reemplaza
    Usuario ||--o{ CodigoRecuperacion : solicita
    Usuario ||--o{ Archivo : posee
    Archivo o|--o| Usuario : avatar
    Archivo o|--o| Negocio : logo
    Archivo ||--o{ ProductoImagen : versiones
    Archivo o|--o{ Compra : adjunto
    Archivo o|--o{ MovimientoFinanciero : comprobante
```

### Inventario, compras y producción

```mermaid
erDiagram
    Usuario ||--o{ Categoria : organiza
    Categoria ||--o{ Producto : clasifica
    Producto ||--o{ ProductoImagen : muestra
    Proveedor o|--o{ Producto : provee
    Proveedor o|--o{ MateriaPrima : abastece
    Proveedor ||--o{ Compra : factura
    Compra ||--|{ CompraDetalle : contiene
    Compra ||--o| CuentaPorPagar : origina
    CuentaPorPagar ||--o{ PagoProveedor : recibe
    Producto o|--o{ CompraDetalle : articulo
    MateriaPrima o|--o{ CompraDetalle : insumo
    Producto ||--o{ Receta : resultado
    Receta ||--|{ RecetaInsumo : requiere
    MateriaPrima ||--o{ RecetaInsumo : componente
    Receta ||--o{ LoteProduccion : define
    Producto o|--o{ LoteProduccion : resultado
    Producto o|--o{ AjusteInventario : corrige
    MateriaPrima o|--o{ AjusteInventario : corrige
    Producto o|--o{ MovimientoInventario : unidades
    MateriaPrima o|--o{ MovimientoInventario : cantidad
    AjusteInventario o|--o{ MovimientoInventario : ajuste
    LoteProduccion o|--o{ MovimientoInventario : consumo_o_entrada
    Compra o|--o{ MovimientoInventario : entrada
    Venta o|--o{ MovimientoInventario : salida
    Devolucion o|--o{ MovimientoInventario : reingreso
```

### Ventas y pedidos

```mermaid
erDiagram
    Cliente ||--o{ Pedido : solicita
    Cliente o|--o{ Venta : compra
    Pedido ||--|{ PedidoDetalle : contiene
    Producto ||--o{ PedidoDetalle : reservado
    Pedido ||--|{ PedidoHistorialEstado : registra
    Pedido o|--o{ Venta : entrega
    Venta ||--|{ VentaDetalle : contiene
    Producto ||--o{ VentaDetalle : vendido
    Venta o|--o{ Cobro : recibe
    Pedido o|--o{ Cobro : anticipo
    VentaDetalle o|--o{ Devolucion : devuelve
    Pedido o|--o{ Devolucion : cancelacion
```

### Caja, cuentas y espacio personal

```mermaid
erDiagram
    Usuario ||--o{ Cuenta : posee
    Cuenta ||--o{ Transferencia : origen
    Cuenta ||--o{ Transferencia : destino
    Cuenta ||--o{ CierreCaja : concilia
    Cuenta ||--o{ Cobro : recibe
    Cuenta o|--o{ Compra : contado
    Cuenta ||--o{ PagoProveedor : paga
    Cuenta ||--o{ MovimientoFinanciero : registra
    CategoriaFinanciera o|--o{ MovimientoFinanciero : clasifica
    CategoriaPersonal o|--o{ MovimientoFinanciero : clasifica
    Transferencia o|--o{ MovimientoFinanciero : contrapartidas
    Cobro o|--o{ MovimientoFinanciero : ingreso
    Compra o|--o{ MovimientoFinanciero : contado
    PagoProveedor o|--o{ MovimientoFinanciero : egreso
    Devolucion o|--o{ MovimientoFinanciero : reembolso
    MovimientoFinanciero o|--o{ MovimientoFinanciero : origen
    Cuenta ||--o{ IngresoPersonal : deposita
    Cuenta ||--o{ GastoPersonal : descuenta
    IngresoPersonal o|--o{ IngresoPersonal : recurrencia
    GastoPersonal o|--o{ GastoPersonal : recurrencia
    IngresoPersonal o|--o{ MovimientoFinanciero : abono
    GastoPersonal o|--o{ MovimientoFinanciero : cargo
    CategoriaPersonal o|--o{ IngresoPersonal : fuente
    CategoriaPersonal ||--o{ GastoPersonal : destino
    CategoriaPersonal ||--o{ Presupuesto : limita
    CategoriaPersonal o|--o{ GastoHormiga : desglosa
    Usuario ||--o{ Recordatorio : programa
    Usuario ||--o{ MetaAhorro : establece
```

## Mantenimiento de la base

```bash
dotnet ef migrations has-pending-model-changes --project Gestion360.Infrastructure
dotnet ef migrations script --idempotent --project Gestion360.Infrastructure --output Gestion360.sql
```

Las pruebas locales crean el esquema relacional en SQLite y simulan la versión de fila. La prueba de migración usa el proveedor de SQL Server, contrasta el modelo con el snapshot y analiza la sintaxis T-SQL del script idempotente. Para validar el motor, las restricciones y el comportamiento nativo de `rowversion` se necesita una instancia de SQL Server.
