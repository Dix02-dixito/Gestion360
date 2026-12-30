using System.Globalization;
using System.IO.Compression;
using ClosedXML.Excel;
using Gestion360.Application;
using Gestion360.Application.Comercio;
using Gestion360.Domain;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Gestion360.Infrastructure.Documentos;

public sealed class ExcelProductos : IExcelProductos
{
    private static readonly string[] Titulos =
        ["SKU", "Nombre", "Categoría", "RUC proveedor", "Costo", "Precio", "Stock inicial", "Stock mínimo", "Ubicación", "Descripción"];

    public byte[] Plantilla(List<string> categorias, List<string> proveedores)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Productos");
        for (var i = 0; i < Titulos.Length; i++) hoja.Cell(1, i + 1).Value = Titulos[i];
        var cabecera = hoja.Range("A1:J1");
        cabecera.Style.Font.Bold = true;
        cabecera.Style.Fill.BackgroundColor = XLColor.FromHtml("#144761");
        cabecera.Style.Font.FontColor = XLColor.White;
        hoja.Columns(1, 10).Width = 22;
        hoja.Column(1).Style.NumberFormat.Format = "@";
        hoja.Column(4).Style.NumberFormat.Format = "@";
        hoja.Columns(5, 6).Style.NumberFormat.Format = "\"S/ \"#,##0.00";
        hoja.SheetView.FreezeRows(1);
        var referencias = libro.AddWorksheet("Referencias");
        referencias.Cell("A1").Value = "Categorías disponibles";
        referencias.Cell("B1").Value = "RUC de proveedores (opcional)";
        referencias.Columns(1, 2).Width = 32;
        referencias.Cell("A2").InsertData(categorias.Order());
        referencias.Cell("B2").InsertData(proveedores.Order());
        using var resultado = new MemoryStream();
        libro.SaveAs(resultado);
        return resultado.ToArray();
    }

    public List<FilaProducto> Leer(Stream archivo, CancellationToken ct)
    {
        try
        {
            using (var zip = new ZipArchive(archivo, ZipArchiveMode.Read, leaveOpen: true))
            {
                if (zip.Entries.Count > 200 || zip.Entries.Sum(e => e.Length) > 30 * 1024 * 1024)
                    throw ErrorApi.CampoInvalido("archivo", "El libro descomprimido supera el límite permitido.");
            }
            archivo.Position = 0;
            using var libro = new XLWorkbook(archivo);
            if (!libro.TryGetWorksheet("Productos", out var hoja) ||
                Titulos.Where((titulo, i) => hoja.Cell(1, i + 1).GetString() != titulo).Any())
                throw ErrorApi.CampoInvalido("archivo", "Descarga la plantilla y conserva sus columnas.");
            var ultima = hoja.LastRowUsed()?.RowNumber() ?? 0;
            if (ultima > 1001) throw ErrorApi.CampoInvalido("archivo", "Máximo 1000 filas de productos.");
            var productos = new List<FilaProducto>();
            foreach (var fila in hoja.RowsUsed().Skip(1))
            {
                ct.ThrowIfCancellationRequested();
                var n = fila.RowNumber();
                if (fila.CellsUsed().Any(c => c.HasFormula))
                    throw ErrorApi.CampoInvalido($"filas[{n}]", "La importación no acepta fórmulas.");
                string Texto(int columna) => fila.Cell(columna).GetString().Trim();
                decimal Numero(int columna)
                {
                    if (fila.Cell(columna).DataType == XLDataType.Number) return fila.Cell(columna).GetValue<decimal>();
                    if (decimal.TryParse(Texto(columna), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                        CultureInfo.InvariantCulture, out var numero)) return numero;
                    throw ErrorApi.CampoInvalido($"filas[{n}]", $"Revisa la columna {Titulos[columna - 1]}.");
                }
                int Entero(int columna)
                {
                    var valor = Numero(columna);
                    if (valor < 0 || valor > int.MaxValue || decimal.Truncate(valor) != valor)
                        throw ErrorApi.CampoInvalido($"filas[{n}]", "El stock debe ser entero no negativo.");
                    return (int)valor;
                }
                productos.Add(new(n, Texto(1), Texto(2), Texto(3), Texto(4), Numero(5), Numero(6),
                    Texto(7) == "" ? 0 : Entero(7), Texto(8) == "" ? null : Entero(8), Texto(9), Texto(10)));
            }
            if (productos.Count == 0) throw ErrorApi.CampoInvalido("archivo", "El libro no contiene productos.");
            return productos;
        }
        catch (Exception ex) when (ex is not (ErrorApi or OperationCanceledException or OutOfMemoryException))
        {
            throw ErrorApi.CampoInvalido("archivo", "El libro XLSX no es válido.");
        }
    }
}

public sealed class Comprobantes : IComprobantes
{
    public byte[] Generar(Negocio negocio, VentaDto venta)
    {
        var cultura = CultureInfo.GetCultureInfo("es-PE");
        string Soles(decimal monto) => "S/ " + monto.ToString("N2", cultura);
        var lima = TimeZoneInfo.ConvertTimeFromUtc(venta.Fecha, TimeZoneInfo.FindSystemTimeZoneById("America/Lima"));
        return Document.Create(documento => documento.Page(pagina =>
        {
            pagina.Size(PageSizes.A4);
            pagina.Margin(36);
            pagina.DefaultTextStyle(t => t.FontSize(10));
            pagina.Header().Column(c =>
            {
                c.Item().Text(negocio.Nombre).FontColor("#144761").Bold().FontSize(19);
                var identificacion = string.Join("  ·  ", new[] {
                    negocio.Ruc is null ? null : $"RUC {negocio.Ruc}", negocio.Direccion
                }.Where(dato => !string.IsNullOrWhiteSpace(dato)));
                if (identificacion.Length > 0) c.Item().Text(identificacion);
                c.Item().PaddingVertical(12).Text($"Comprobante de venta {venta.Numero}  ·  {venta.Estado}").Bold().FontSize(14);
            });
            pagina.Content().Column(c =>
            {
                c.Spacing(8);
                c.Item().Text($"Cliente: {venta.Cliente}");
                c.Item().Text($"Fecha: {lima:dd/MM/yyyy HH:mm} (Lima)   |   Método: {venta.Metodo}");
                c.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(4);
                        cols.RelativeColumn();
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(2);
                    });
                    tabla.Header(h =>
                    {
                        foreach (var titulo in new[] { "Producto", "Cant.", "Precio", "Descuento", "Total" })
                            h.Cell().Background("#144761").Padding(5).Text(titulo).FontColor(Colors.White).Bold();
                    });
                    foreach (var item in venta.Items)
                    {
                        foreach (var valor in new[] { item.Producto, item.Cantidad.ToString(), Soles(item.PrecioUnitario), Soles(item.Descuento), Soles(item.Total) })
                            tabla.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(valor);
                    }
                });
                c.Item().Text(venta.PreciosConIgv ? "Precios con IGV." : "Precios sin IGV. Los totales incluyen IGV.");
                c.Item().AlignRight().Text($"Subtotal: {Soles(venta.Subtotal)}   |   Descuento: {Soles(venta.Descuento)}");
                c.Item().AlignRight().Text($"Base imponible: {Soles(venta.BaseImponible)}   |   IGV 18 %: {Soles(venta.Igv)}");
                c.Item().AlignRight().Text($"Total: {Soles(venta.Total)}").Bold().FontSize(14);
                c.Item().AlignRight().Text($"Recibido: {Soles(venta.MontoRecibido)}   |   Vuelto: {Soles(venta.Vuelto)}   |   Pendiente: {Soles(venta.SaldoPendiente)}");
            });
            pagina.Footer().AlignCenter().Text("Comprobante interno de Gestión360. Sin validez tributaria ante SUNAT.").FontSize(9);
        })).GeneratePdf();
    }
}
