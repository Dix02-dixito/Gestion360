using Gestion360.Application.Comercio;
using Gestion360.Application.Configuracion;
using Gestion360.Application.Finanzas;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Cuentas del administrador en los espacios Negocio y Personal.</summary>
[Route("api/v1/cuentas")]
public sealed class CuentasController(ISender bus) : ArchivablesController(bus, RecursoComercial.Cuenta)
{
    /// <summary>Filtra cuentas por espacio, tipo y estado. Permite buscar por nombre, banco o referencia.</summary>
    [HttpGet, ProducesResponseType<Pagina<CuentaDto>>(200)]
    public Task<Pagina<CuentaDto>> Listar([FromQuery] ListarCuentas filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Devuelve el patrimonio total y el saldo de cada espacio en soles.</summary>
    [HttpGet("resumen"), ProducesResponseType<PatrimonioDto>(200)]
    public Task<PatrimonioDto> Resumen(CancellationToken ct) => Bus.Send(new ResumenCuentas(), ct);

    /// <summary>Consulta la apertura, el saldo vigente y la versión de una cuenta.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<CuentaDto>(200)]
    public Task<CuentaDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerCuenta(id), ct);

    /// <summary>Abre una cuenta con saldo inicial no negativo.</summary>
    [HttpPost, ProducesResponseType<CuentaDto>(200)]
    public Task<CuentaDto> Crear(DatosCuenta datos, CancellationToken ct) => Bus.Send(new GuardarCuenta(null, datos), ct);

    /// <summary>Actualiza los datos de la cuenta conservando el espacio y el saldo de apertura.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<CuentaDto>(200)]
    public Task<CuentaDto> Actualizar(Guid id, DatosCuenta datos, CancellationToken ct) => Bus.Send(new GuardarCuenta(id, datos), ct);

    /// <summary>Consulta el historial paginado de la cuenta, incluidas transferencias y reversiones.</summary>
    [HttpGet("{id:guid}/movimientos"), ProducesResponseType<Pagina<MovimientoDto>>(200)]
    public Task<Pagina<MovimientoDto>> Movimientos(Guid id, [FromQuery] FiltrosCaja filtros, CancellationToken ct) =>
        Bus.Send(new ListarCaja(filtros, id), ct);
}

/// <summary>Traspasos entre cuentas del mismo administrador.</summary>
[Route("api/v1/transferencias")]
public sealed class TransferenciasController(ISender bus) : PrivadoController(bus)
{
    /// <summary>Consulta las transferencias por origen, destino, espacio, tipo, estado y fecha.</summary>
    [HttpGet, ProducesResponseType<Pagina<TransferenciaDto>>(200)]
    public Task<Pagina<TransferenciaDto>> Listar([FromQuery] ListarTransferencias filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Muestra las dos cuentas y la clasificación de una transferencia.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<TransferenciaDto>(200)]
    public Task<TransferenciaDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerTransferencia(id), ct);

    /// <summary>Carga el origen y abona el destino en una única transacción. Clasifica los retiros y aportes del propietario.</summary>
    [HttpPost, ProducesResponseType<TransferenciaDto>(200)]
    public Task<TransferenciaDto> Crear(CrearTransferencia datos, CancellationToken ct) => Bus.Send(datos, ct);
}
