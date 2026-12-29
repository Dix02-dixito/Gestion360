using Gestion360.Application;
using Gestion360.Application.Abastecimiento;
using UglyToad.PdfPig;

namespace Gestion360.Infrastructure.Archivos;

public sealed class ValidadorPdf : IValidadorPdf
{
    public void Validar(byte[] contenido)
    {
        try
        {
            using var doc = PdfDocument.Open(contenido, new ParsingOptions { UseLenientParsing = false });
            if (!doc.IsEncrypted && doc.NumberOfPages > 0) return;
        }
        catch (Exception e) when (e is not OutOfMemoryException and not OperationCanceledException)
        {
            throw ErrorApi.CampoInvalido("archivo", "El comprobante PDF está dañado o protegido.");
        }
        throw ErrorApi.CampoInvalido("archivo", "El PDF debe tener páginas y estar sin cifrar.");
    }
}
