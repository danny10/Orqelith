using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Estructura.Dto;

public sealed record UnidadDto(Guid Id, string Tipo, string Codigo, string Nombre, bool Activa, Guid Version);
public sealed record UnidadesContextoDto(Guid OrganizacionId, Guid ContextoId, int Pagina, bool HayMas, IReadOnlyList<UnidadDto> Unidades)
{
    public int TamanoPagina
    {
        get; init;
    }
    public int TotalRegistros
    {
        get; init;
    }
    public int TotalPaginas => TamanoPagina > 0 ? (int)Math.Ceiling((double)TotalRegistros / TamanoPagina) : 0;
}
public sealed record CrearUnidadDto(Guid OrganizacionId, Guid ContextoId,
    [param: Required, StringLength(24)] string Tipo,
    [param: Required, StringLength(40)] string Codigo,
    [param: Required, StringLength(180)] string Nombre,
    [param: Required, StringLength(500, MinimumLength = 5)] string Motivo);
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed class ActualizarUnidadDto : IValidatableObject
{
    public Guid OrganizacionId
    {
        get; set;
    }
    public Guid ContextoId
    {
        get; set;
    }
    public Guid Version
    {
        get; set;
    }
    [Required, StringLength(500, MinimumLength = 5)] public string Motivo { get; set; } = string.Empty;
    private readonly HashSet<string> _present = new();
    private string? _nombre;
    private bool? _activa;
    [StringLength(180)]
    public string? Nombre
    {
        get => _nombre; set => OrqelithCommon.Dto.PatchFields.Set(_present, ref _nombre, value);
    }
    public bool? Activa
    {
        get => _activa; set => OrqelithCommon.Dto.PatchFields.Set(_present, ref _activa, value);
    }
    public bool HasNombre() => _present.Contains(nameof(Nombre));
    public bool HasActiva() => _present.Contains(nameof(Activa));
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var error in OrqelithCommon.Dto.PatchFields.Validate(_present, (nameof(Nombre), Nombre)))
            yield return error;
        if (HasActiva() && !Activa.HasValue)
            yield return new ValidationResult("Estado obligatorio cuando se envía.", new[] { nameof(Activa) });
    }
}
