using FluentValidation;
using Mapster;
using MapsterMapper;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Gestion360.Application;

public static class Dependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection services)
    {
        var assembly = typeof(Dependencias).Assembly;
        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(assembly);
            config.AddOpenBehavior(typeof(Validacion<,>));
            config.AddOpenBehavior(typeof(Comercio.Transaccion<,>));
        });
        services.AddValidatorsFromAssembly(assembly);
        var mapster = new TypeAdapterConfig();
        mapster.Scan(assembly);
        services.AddSingleton(mapster);
        services.AddScoped<IMapper, Mapper>();
        return services;
    }
}

internal sealed class Validacion<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var errores = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            var resultado = await validator.ValidateAsync(request, cancellationToken);
            errores.AddRange(resultado.Errors);
        }
        if (errores.Count > 0) throw new ValidationException(errores);
        return await next(cancellationToken);
    }
}
