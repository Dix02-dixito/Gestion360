using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Gestion360.Api.Configuracion;

internal static class Documentacion
{
    public static void AgregarDocumentacion(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Gestión360", Version = "v1" });
            options.CustomOperationIds(d => $"{d.ActionDescriptor.RouteValues["controller"]}_{d.ActionDescriptor.RouteValues["action"]}");
            options.DescribeAllParametersInCamelCase();
            options.SupportNonNullableReferenceTypes();
            options.NonNullableReferenceTypesAsRequired();
            options.UseAllOfToExtendReferenceSchemas();
            options.SchemaFilter<ParametrosOpcionales>();
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Gestion360.Api.xml"));
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Usa el accessToken devuelto al iniciar sesión."
            });
            options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", doc)] = []
            });
            options.OperationFilter<Ejemplos>();
        });
    }
}

internal sealed class Ejemplos : IOperationFilter
{
    private static readonly JsonObject Catalogo = Cargar();

    private static JsonObject Cargar()
    {
        using var datos = typeof(Ejemplos).Assembly.GetManifestResourceStream("Gestion360.Ejemplos")
            ?? throw new InvalidOperationException("No se encontró el catálogo de ejemplos.");
        return JsonNode.Parse(datos)!.AsObject();
    }

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.OperationId?.StartsWith("Auth_") == true) operation.Security = [];
        if (operation.RequestBody is OpenApiRequestBody cuerpo && operation.OperationId != "Devoluciones_Aprobar")
        {
            cuerpo.Required = true;
            if (cuerpo.Content?.TryGetValue("multipart/form-data", out var formulario) == true &&
                formulario.Schema is OpenApiSchema { Properties: not null } esquema && esquema.Properties.ContainsKey("archivo"))
                esquema.Required = new HashSet<string> { "archivo" };
        }
        if (operation.Responses != null)
        {
            var ordenadas = operation.Responses.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray();
            operation.Responses.Clear();
            foreach (var (status, respuesta) in ordenadas)
                operation.Responses.Add(status, respuesta);
            foreach (var (status, respuesta) in operation.Responses)
            {
                if (status == "200" && respuesta.Content?.ContainsKey("application/json") == true)
                {
                    respuesta.Content.Remove("text/plain");
                    respuesta.Content.Remove("text/json");
                }
                if (status[0] is not ('4' or '5') || respuesta.Content == null ||
                    !respuesta.Content.TryGetValue("application/json", out var contenido)) continue;
                respuesta.Content.Clear();
                respuesta.Content["application/problem+json"] = contenido;
            }
        }
        if (operation.OperationId is { } id && Catalogo[id] is JsonObject ejemplo)
        {
            if (ejemplo["solicitud"] is { } datos && operation.RequestBody?.Content?.TryGetValue("application/json", out var solicitud) == true)
                solicitud.Example = datos.DeepClone();
            if (ejemplo["respuesta"] is { } resultado && operation.Responses?["200"].Content?.TryGetValue("application/json", out var contenido) == true)
                contenido.Example = resultado.DeepClone();
        }
        EjemplosAbastecimiento.Aplicar(operation);
        EjemplosFinanzas.Aplicar(operation);
        EjemplosPersonal.Aplicar(operation);
        if (operation.OperationId != "Auth_Login") return;
        if (operation.RequestBody?.Content?.TryGetValue("application/json", out var entrada) == true)
            entrada.Example = JsonNode.Parse("""{"correo":"jesus.rivera@neogear.pe","password":"Demo2026!"}""");
        if (operation.Responses?["200"].Content?.TryGetValue("application/json", out var salida) == true)
            salida.Example = JsonNode.Parse("""
                {"accessToken":"jwt-de-ejemplo","expiraEn":"2026-08-06T15:15:00Z",
                 "refreshToken":"token-de-ejemplo","refreshExpiraEn":"2026-08-13T15:00:00Z"}
                """);
    }
}

internal sealed class ParametrosOpcionales : ISchemaFilter
{
    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is not OpenApiSchema { Properties: not null } objeto ||
            context.Type.Namespace?.StartsWith("Gestion360.", StringComparison.Ordinal) != true) return;
        foreach (var parametro in context.Type.GetConstructors().SelectMany(c => c.GetParameters()))
        {
            if (parametro.Name == null || !parametro.HasDefaultValue) continue;
            var nombre = System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(parametro.Name);
            objeto.Required?.Remove(nombre);
            if (parametro.DefaultValue == null || !objeto.Properties.TryGetValue(nombre, out var propiedad) ||
                propiedad is not OpenApiSchema campo || campo.Default != null) continue;
            campo.Default = parametro.DefaultValue is Enum e ? JsonValue.Create(e.ToString()) :
                System.Text.Json.JsonSerializer.SerializeToNode(parametro.DefaultValue);
        }
    }
}
