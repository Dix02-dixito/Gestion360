using Gestion360.Application.Configuracion;
using Gestion360.Application.Personal;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Gestion360.Api.Controllers;

/// <summary>Gestión de ingresos personales.</summary>
[Route("api/v1/personal/ingresos")]
public sealed class IngresosPersonalesController(ISender bus) : PersonalArchivableController(bus, RecursoPersonal.Ingreso)
{
    /// <summary>Filtra y pagina ingresos personales por estado y campos de búsqueda.</summary>
    [HttpGet, ProducesResponseType<Pagina<IngresoPersonalDto>>(200)]
    public Task<Pagina<IngresoPersonalDto>> Listar([FromQuery] FiltrosPersonales filtros, CancellationToken ct) => Bus.Send(new ListarIngresos(filtros), ct);

    /// <summary>Devuelve el detalle del registro personal y su versión actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<IngresoPersonalDto>(200)]
    public Task<IngresoPersonalDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerIngreso(id), ct);

    /// <summary>Registra un ingreso y programa sus vencimientos según la frecuencia.</summary>
    [HttpPost, ProducesResponseType<IngresoPersonalDto>(200)]
    public Task<IngresoPersonalDto> Crear(DatosIngreso datos, CancellationToken ct) => Bus.Send(new GuardarIngreso(null, datos), ct);

    /// <summary>Actualiza la ficha y verifica la versión obtenida en la última lectura.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<IngresoPersonalDto>(200)]
    public Task<IngresoPersonalDto> Actualizar(Guid id, DatosIngreso datos, CancellationToken ct) => Bus.Send(new GuardarIngreso(id, datos), ct);
}

/// <summary>Gestión de gastos personales.</summary>
[Route("api/v1/personal/gastos")]
public sealed class GastosPersonalesController(ISender bus) : PersonalArchivableController(bus, RecursoPersonal.Gasto)
{
    /// <summary>Filtra y pagina gastos personales por estado y campos de búsqueda.</summary>
    [HttpGet, ProducesResponseType<Pagina<GastoPersonalDto>>(200)]
    public Task<Pagina<GastoPersonalDto>> Listar([FromQuery] FiltrosPersonales filtros, CancellationToken ct) => Bus.Send(new ListarGastos(filtros), ct);

    /// <summary>Devuelve el detalle del registro personal y su versión actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<GastoPersonalDto>(200)]
    public Task<GastoPersonalDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerGasto(id), ct);

    /// <summary>Registra un gasto en una categoría personal y comprueba los fondos disponibles.</summary>
    [HttpPost, ProducesResponseType<GastoPersonalDto>(200)]
    public Task<GastoPersonalDto> Crear(DatosGasto datos, CancellationToken ct) => Bus.Send(new GuardarGasto(null, datos), ct);

    /// <summary>Actualiza la ficha y verifica la versión obtenida en la última lectura.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<GastoPersonalDto>(200)]
    public Task<GastoPersonalDto> Actualizar(Guid id, DatosGasto datos, CancellationToken ct) => Bus.Send(new GuardarGasto(id, datos), ct);
}

/// <summary>Gestión de categorías personales.</summary>
[Route("api/v1/personal/categorias")]
public sealed class CategoriasPersonalesController(ISender bus) : PersonalArchivableController(bus, RecursoPersonal.Categoria)
{
    /// <summary>Filtra y pagina categorías personales por estado y campos de búsqueda.</summary>
    [HttpGet, ProducesResponseType<Pagina<CategoriaPersonalDto>>(200)]
    public Task<Pagina<CategoriaPersonalDto>> Listar([FromQuery] ListarCategoriasPersonales filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Devuelve el detalle del registro personal y su versión actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<CategoriaPersonalDto>(200)]
    public Task<CategoriaPersonalDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerCategoriaPersonal(id), ct);

    /// <summary>Crea una categoría de Gasto o Ingreso con su ícono.</summary>
    [HttpPost, ProducesResponseType<CategoriaPersonalDto>(200)]
    public Task<CategoriaPersonalDto> Crear(DatosCategoriaPersonal datos, CancellationToken ct) => Bus.Send(new GuardarCategoriaPersonal(null, datos), ct);

    /// <summary>Actualiza la ficha y verifica la versión obtenida en la última lectura.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<CategoriaPersonalDto>(200)]
    public Task<CategoriaPersonalDto> Actualizar(Guid id, DatosCategoriaPersonal datos, CancellationToken ct) => Bus.Send(new GuardarCategoriaPersonal(id, datos), ct);
}

/// <summary>Gestión de recordatorios.</summary>
[Route("api/v1/personal/recordatorios")]
public sealed class RecordatoriosController(ISender bus) : PersonalArchivableController(bus, RecursoPersonal.Recordatorio)
{
    /// <summary>Filtra y pagina recordatorios por estado y campos de búsqueda.</summary>
    [HttpGet, ProducesResponseType<Pagina<RecordatorioDto>>(200)]
    public Task<Pagina<RecordatorioDto>> Listar([FromQuery] ListarRecordatorios filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Devuelve el detalle del registro personal y su versión actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<RecordatorioDto>(200)]
    public Task<RecordatorioDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerRecordatorio(id), ct);

    /// <summary>Crea un aviso puntual o periódico sin afectar saldos.</summary>
    [HttpPost, ProducesResponseType<RecordatorioDto>(200)]
    public Task<RecordatorioDto> Crear(DatosRecordatorio datos, CancellationToken ct) => Bus.Send(new GuardarRecordatorio(null, datos), ct);

    /// <summary>Actualiza la ficha y verifica la versión obtenida en la última lectura.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<RecordatorioDto>(200)]
    public Task<RecordatorioDto> Actualizar(Guid id, DatosRecordatorio datos, CancellationToken ct) => Bus.Send(new GuardarRecordatorio(id, datos), ct);
}

/// <summary>Gestión de gastos hormiga.</summary>
[Route("api/v1/personal/gastos-hormiga")]
public sealed class GastosHormigaController(ISender bus) : PersonalArchivableController(bus, RecursoPersonal.Hormiga)
{
    /// <summary>Filtra y pagina gastos hormiga por estado y campos de búsqueda.</summary>
    [HttpGet, ProducesResponseType<Pagina<GastoHormigaDto>>(200)]
    public Task<Pagina<GastoHormigaDto>> Listar([FromQuery] ListarHormiga filtros, CancellationToken ct) => Bus.Send(filtros, ct);

    /// <summary>Devuelve el detalle del registro personal y su versión actual.</summary>
    [HttpGet("{id:guid}"), ProducesResponseType<GastoHormigaDto>(200)]
    public Task<GastoHormigaDto> Obtener(Guid id, CancellationToken ct) => Bus.Send(new VerHormiga(id), ct);

    /// <summary>Registra el costo unitario y frecuencia mensual para el análisis de hábitos.</summary>
    [HttpPost, ProducesResponseType<GastoHormigaDto>(200)]
    public Task<GastoHormigaDto> Crear(DatosHormiga datos, CancellationToken ct) => Bus.Send(new GuardarHormiga(null, datos), ct);

    /// <summary>Actualiza la ficha y verifica la versión obtenida en la última lectura.</summary>
    [HttpPut("{id:guid}"), ProducesResponseType<GastoHormigaDto>(200)]
    public Task<GastoHormigaDto> Actualizar(Guid id, DatosHormiga datos, CancellationToken ct) => Bus.Send(new GuardarHormiga(id, datos), ct);

    /// <summary>Compara el costo mensual con el mes anterior y estima su peso anual.</summary>
    [HttpGet("analisis"), ProducesResponseType<AnalisisHormigaDto>(200)]
    public Task<AnalisisHormigaDto> Analisis([FromQuery] AnalisisHormiga filtros, CancellationToken ct) => Bus.Send(filtros, ct);
}
