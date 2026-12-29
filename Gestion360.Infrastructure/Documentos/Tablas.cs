using System.Collections;
using System.Text.RegularExpressions;
using Gestion360.Application.Exportaciones;

namespace Gestion360.Infrastructure.Documentos;

internal sealed record Tabla(string Nombre, string[] Campos, List<Dictionary<string, object?>> Filas, bool Resumen)
{
    public static string Etiqueta(string nombre) => nombre switch
    {
        "Sku" => "SKU",
        "Ruc" => "RUC",
        "CreatedAt" => "Creación UTC",
        "UpdatedAt" => "Actualización UTC",
        "CreatedBy" => "Creado por",
        "UpdatedBy" => "Actualizado por",
        _ => Regex.Replace(nombre, "(?<=[a-z0-9])(?=[A-Z])", " ")
    };

    public static bool Porcentaje(string campo) => campo.Contains("Porcentaje") || campo is "Margen" or "TasaAhorro"
        or "RendimientoPorcentaje" || campo.StartsWith("KpisMargenRentabilidad");
    public static bool Moneda(string campo) => !Porcentaje(campo) &&
        !campo.StartsWith("KpisPedidosPendientes") && !campo.StartsWith("KpisProductosStockBajo") && campo is not ("Cantidad" or "Stock" or "StockInicial" or
        "StockMinimo" or "StockResultante" or "DiasParaAgotar" or "Rotacion" or "Rendimiento" or "Faltante" or "Necesario" or
        "Requerido" or "VariacionStock" or "Desperdicio" or "CantidadRequerida" or "CantidadDisponible");
    public static bool Sumar(string campo) => campo is "Total" or "Importe" or "Monto" or "Stock" or "Unidades" or
        "Cantidad" or "Saldo" or "SaldoPendiente" or "ValorInventario" or "ValorTotal" or "Subtotal" or "Descuento" or
        "Igv" or "Ventas" or "VentasNetas" or "Ingresos" or "Egresos" or "Gastos" or "Ganancia" or "GananciaNeta" or
        "GananciaBruta" or "CostoVentas" or "Cobros" or "Presupuesto" or "Gastado" or "Disponible" or "TotalMensual" or
        "TotalAnual" or "Deuda" or "Ahorro" or "MontoInmovilizado" or "TotalComprado" or "Anticipo" or "BaseImponible";

    public static List<Tabla> Crear(Libro libro, CancellationToken ct)
    {
        var tablas = new List<Tabla>();
        foreach (var grupo in libro.Secciones.GroupBy(x => x.Titulo))
        {
            var campos = new HashSet<string>();
            var filas = new List<Dictionary<string, object?>>();
            foreach (var seccion in grupo)
            {
                if (libro.Backup) campos.Add("Entidad");
                foreach (var p in seccion.Tipo.GetProperties())
                    if (!EsLista(p.PropertyType) && Simple(p.PropertyType)) campos.Add(p.Name);
                foreach (var fila in seccion.Filas)
                {
                    ct.ThrowIfCancellationRequested();
                    var datos = new Dictionary<string, object?>();
                    if (libro.Backup) datos["Entidad"] = seccion.Tipo.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)
                        ? "Usuario" : seccion.Tipo.Name;
                    Leer(fila, datos, "", tablas);
                    campos.UnionWith(datos.Keys);
                    filas.Add(datos);
                }
            }
            tablas.Add(new(grupo.Key, campos.ToArray(), filas, grupo.First().Resumen));
        }
        return tablas.OrderByDescending(t => t.Resumen).ToList();
    }

    private static bool Simple(Type tipo) => tipo.IsValueType || tipo == typeof(string) || tipo == typeof(byte[]);
    private static bool EsLista(Type tipo) => tipo.IsGenericType && tipo.GetGenericTypeDefinition() == typeof(List<>);

    // Las series de un panel se muestran por separado. Se mantiene la clave de la fila padre para series anidadas.
    private static void Leer(object fila, Dictionary<string, object?> datos, string prefijo, List<Tabla> tablas)
    {
        foreach (var p in fila.GetType().GetProperties())
        {
            var valor = p.GetValue(fila);
            var clave = prefijo + p.Name;
            if (Simple(p.PropertyType)) datos[clave] = valor;
            else if (EsLista(p.PropertyType) && valor is IEnumerable lista)
            {
                var titulo = Etiqueta(clave);
                var tabla = tablas.FirstOrDefault(t => t.Nombre == titulo);
                if (tabla == null)
                {
                    var columnas = p.PropertyType.GenericTypeArguments[0].GetProperties()
                        .Where(c => Simple(c.PropertyType)).Select(c => c.Name);
                    if (p.Name == "Meses") columnas = new[] { "CategoriaId", "Categoria" }.Concat(columnas);
                    tabla = new(titulo, columnas.ToArray(), [], false);
                    tablas.Add(tabla);
                }
                foreach (var elemento in lista)
                {
                    var detalle = new Dictionary<string, object?>();
                    if (p.Name == "Meses")
                    {
                        detalle["CategoriaId"] = datos.GetValueOrDefault("CategoriaId");
                        detalle["Categoria"] = datos.GetValueOrDefault("Categoria");
                    }
                    Leer(elemento, detalle, "", tablas);
                    tabla.Filas.Add(detalle);
                }
            }
            else if (valor != null) Leer(valor, datos, clave, tablas);
        }
    }
}
