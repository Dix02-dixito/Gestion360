using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Gestion360.Application.Exportaciones;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace Gestion360.Infrastructure.Documentos;

public sealed class GeneradorInformes : IGeneradorInformes
{
    private const string Azul = "#123955";
    private const string Verde = "#006B61";
    private const string Claro = "#EFF7F6";
    private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    public byte[] Generar(Libro libro, string formato, CancellationToken ct)
    {
        var tablas = Tabla.Crear(libro, ct);
        return formato switch
        {
            "xlsx" => Excel(libro, tablas, ct),
            "csv" => Csv(tablas, ct),
            "pdf" => Pdf(libro, tablas, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(formato))
        };
    }

    private static string Texto(object? valor) => valor switch
    {
        null => "",
        byte[] bytes => Convert.ToBase64String(bytes),
        DateTime fecha => fecha.ToString("O", Cultura),
        DateOnly dia => dia.ToString("yyyy-MM-dd", Cultura),
        bool flag => flag ? "Sí" : "No",
        _ => Convert.ToString(valor, Cultura) ?? ""
    };

    private static byte[] Csv(List<Tabla> tablas, CancellationToken ct)
    {
        static string Celda(object? valor)
        {
            var s = Texto(valor);
            if (valor is string && (s.TrimStart().FirstOrDefault() is '=' or '-' or '+' or '@' || s.StartsWith('\t')))
                s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
        var texto = new StringBuilder("\uFEFF");
        foreach (var tabla in tablas)
        {
            if (tablas.Count > 1) texto.Append(Celda(tabla.Nombre)).Append("\r\n");
            texto.AppendJoin(',', tabla.Campos.Select(c => Celda(Tabla.Etiqueta(c)))).Append("\r\n");
            foreach (var fila in tabla.Filas)
            {
                ct.ThrowIfCancellationRequested();
                texto.AppendJoin(',', tabla.Campos.Select(c => Celda(fila.GetValueOrDefault(c)))).Append("\r\n");
            }
        }
        return Encoding.UTF8.GetBytes(texto.ToString());
    }

    private static byte[] Excel(Libro libro, List<Tabla> tablas, CancellationToken ct)
    {
        using var archivo = new XLWorkbook();
        foreach (var tabla in tablas)
        {
            ct.ThrowIfCancellationRequested();
            var hoja = archivo.AddWorksheet(tabla.Nombre[..Math.Min(tabla.Nombre.Length, 31)]);
            var n = tabla.Campos.Length;
            var titulo = hoja.Range(1, 1, 1, Math.Max(n, 3)).Merge();
            titulo.FirstCell().Value = $"{libro.Negocio} · {libro.Nombre} · {tabla.Nombre}";
            titulo.Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(XLColor.White);
            titulo.Style.Fill.BackgroundColor = XLColor.FromHtml(Azul);
            hoja.Row(1).Height = 27;
            hoja.Cell(2, 1).Value = $"Generado el {libro.FechaLocal:dd/MM/yyyy HH:mm} (Lima) · {tabla.Filas.Count} registros";
            hoja.Range(2, 1, 2, Math.Max(4, n)).Merge().Style.Font.FontColor = XLColor.FromHtml(Azul);
            var encabezado = hoja.Range(4, 1, 4, n);
            encabezado.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
            encabezado.Style.Fill.BackgroundColor = XLColor.FromHtml(Verde);
            hoja.Row(4).Height = 21;
            hoja.SheetView.FreezeRows(4);
            int final = tabla.Filas.Count + 4;
            for (var i = 0; i < n; i++)
            {
                var campo = tabla.Campos[i];
                int col = i + 1;
                var nombre = Tabla.Etiqueta(campo);
                hoja.Cell(4, col).Value = nombre;
                var ancho = nombre.Length + 6;
                int fila = 4;
                foreach (var item in tabla.Filas)
                {
                    ct.ThrowIfCancellationRequested();
                    fila++;
                    if (!item.TryGetValue(campo, out var valor) || valor == null) continue;
                    var celda = hoja.Cell(fila, col);
                    if (valor is decimal monto)
                    {
                        celda.Value = Tabla.Porcentaje(campo) ? monto / 100m : monto;
                        celda.Style.NumberFormat.Format = Tabla.Porcentaje(campo) ? "0.0%" :
                            Tabla.Moneda(campo) ? "\"S/ \"#,##0.00" : "#,##0.00";
                    }
                    else if (valor is int or long) celda.Value = Convert.ToInt64(valor, Cultura);
                    else if (valor is DateTime fecha && fecha.Year >= 1900)
                    {
                        celda.Value = fecha;
                        celda.Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
                    }
                    else celda.Value = Texto(valor);
                    ancho = Math.Max(ancho, Texto(valor).Length + (valor is decimal ? 9 : 2));
                }
                if (!tabla.Resumen && final > 4 && Tabla.Sumar(campo) &&
                    tabla.Filas.Any(f => f.GetValueOrDefault(campo) is int or long or decimal))
                {
                    var letra = XLHelper.GetColumnLetterFromNumber(col);
                    var total = hoja.Cell(final + 1, col);
                    total.FormulaA1 = $"SUM({letra}5:{letra}{final})";
                    if (tabla.Filas.Any(f => f.GetValueOrDefault(campo) is decimal) && Tabla.Moneda(campo))
                        total.Style.NumberFormat.Format = "\"S/ \"#,##0.00";
                }
                hoja.Column(col).Width = Math.Clamp(ancho, 16, 65);
            }
            hoja.Range(4, 1, final, n).SetAutoFilter();
            if (!tabla.Resumen && final > 4)
            {
                var total = hoja.Range(final + 1, 1, final + 1, n);
                total.Style.Font.Bold = true;
                total.Style.Fill.BackgroundColor = XLColor.FromHtml(Claro);
                if (!total.FirstCell().HasFormula) total.FirstCell().Value = "Totales";
            }
        }
        using var salida = new MemoryStream();
        archivo.SaveAs(salida);
        return salida.ToArray();
    }

    private static string Imprimir(string campo, object? valor)
    {
        if (valor is decimal numero)
        {
            var n = numero.ToString("N2", Cultura);
            return Tabla.Porcentaje(campo) ? n + " %" : Tabla.Moneda(campo) ? "S/ " + n : n;
        }
        return Texto(valor);
    }

    private static byte[] Pdf(Libro libro, List<Tabla> tablas, CancellationToken ct)
    {
        return Document.Create(doc => doc.Page(p =>
        {
            p.Size(PageSizes.A4);
            p.Margin(32);
            p.DefaultTextStyle(t => t.FontSize(9).FontColor(Azul));
            p.Header().PaddingBottom(15).Column(c =>
            {
                c.Item().Text(libro.Negocio).Bold().FontSize(18);
                c.Item().Text(libro.Nombre).FontColor(Verde).FontSize(14);
                c.Item().Text($"Generado el {libro.FechaLocal:dd/MM/yyyy HH:mm} · Lima, Perú");
            });
            p.Content().Column(c =>
            {
                foreach (var tabla in tablas)
                {
                    c.Item().PaddingVertical(7).Text(tabla.Nombre).Bold().FontSize(12);
                    if (tabla.Filas.Count == 0) c.Item().Text("Sin registros para los filtros elegidos.");
                    foreach (var fila in tabla.Filas)
                    {
                        ct.ThrowIfCancellationRequested();
                        c.Item().PaddingBottom(6).Table(t =>
                        {
                            t.ColumnsDefinition(d => { d.RelativeColumn(2); d.RelativeColumn(3); });
                            int i = 0;
                            foreach (var campo in tabla.Campos)
                            {
                                if (fila.GetValueOrDefault(campo) is not { } valor) continue;
                                string fondo = i++ % 2 == 0 ? Claro : "#FFFFFF";
                                t.Cell().Background(fondo).Padding(4).Text(Tabla.Etiqueta(campo)).SemiBold();
                                t.Cell().Background(fondo).Padding(4).AlignRight().Text(Imprimir(campo, valor));
                            }
                        });
                    }
                }
            });
            p.Footer().AlignRight().Text(t => { t.Span("Página "); t.CurrentPageNumber(); t.Span(" de "); t.TotalPages(); });
        })).GeneratePdf();
    }
}
