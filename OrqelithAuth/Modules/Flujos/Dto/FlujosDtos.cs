using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Flujos.Dto;

public sealed record ReglaDto(string Codigo, string Nombre, Guid ResponsableId, bool Activa, Guid Version, string? ResponsableNombre = null, Guid? SegundoResponsableId = null, string? SegundoResponsableNombre = null);
public sealed record ResponsableDto(Guid UsuarioId, string Nombre, string Rol);
public sealed record SolicitudDto(Guid Id, string ReglaCodigo, Guid ReglaVersion, string ReglaNombre, string Titulo, string Motivo, string? MotivoResolucion,
    Guid SolicitanteId, Guid ResponsableId, string Estado, Guid Version, DateTimeOffset CreadaUtc,
    DateTimeOffset? ResueltaUtc, Guid? ResueltaPor, string? SolicitanteNombre = null, string? ResponsableNombre = null, Guid? SiguienteResponsableId = null, Guid? PrimerAprobadorId = null);
public sealed record PaginaFlujoDto<T>(Guid OrganizacionId, Guid ContextoId, int Pagina, bool HayMas, IReadOnlyList<T> Items, bool? AdmiteSolicitudes = null)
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
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed class GuardarReglaDto : IValidatableObject
{
    private readonly HashSet<string> _present = new();
    private string? _nombre;
    private Guid? _responsableId;
    private Guid? _segundoResponsableId;
    private bool? _activa;
    public Guid OrganizacionId
    {
        get; set;
    }
    public Guid ContextoId
    {
        get; set;
    }
    [Required, StringLength(40)] public string Codigo { get; set; } = string.Empty;
    public Guid? Version
    {
        get; set;
    }
    [Required, StringLength(500, MinimumLength = 5)] public string Motivo { get; set; } = string.Empty;
    [StringLength(180)]
    public string? Nombre
    {
        get => _nombre; set => PatchFields.Set(_present, ref _nombre, value);
    }
    public Guid? ResponsableId
    {
        get => _responsableId; set => PatchFields.Set(_present, ref _responsableId, value);
    }
    public Guid? SegundoResponsableId
    {
        get => _segundoResponsableId; set => PatchFields.Set(_present, ref _segundoResponsableId, value);
    }
    public bool? Activa
    {
        get => _activa; set => PatchFields.Set(_present, ref _activa, value);
    }
    public bool Has(string name) => _present.Contains(name);
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var error in PatchFields.Validate(_present, (nameof(Nombre), Nombre)))
            yield return error;
        if (Has(nameof(ResponsableId)) && (!ResponsableId.HasValue || ResponsableId == Guid.Empty))
            yield return new ValidationResult("Responsable obligatorio.", new[] { nameof(ResponsableId) });
        if (Has(nameof(Activa)) && !Activa.HasValue)
            yield return new ValidationResult("Estado obligatorio.", new[] { nameof(Activa) });
    }
}
public sealed record CrearSolicitudDto(Guid OrganizacionId, Guid ContextoId, Guid Id, string ReglaCodigo,
    Guid ReglaVersion, string Titulo, string Motivo, Guid? OrigenSolicitudId = null, Guid? OrigenVersion = null);
public sealed record ResolverSolicitudDto(Guid OrganizacionId, Guid ContextoId, Guid Version, string Accion, string Motivo, Guid? ResponsableId);
