using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using OrqelithCommon.Dto;
using OrqelithAuth.Modules.Users.Dto;
namespace OrqelithAuth.Modules.Organizaciones.Dto;

public sealed class GestionUsuariosListDto : ListRequestDto
{
    public Guid? UsuarioId
    {
        get; set;
    }
    public Guid? OrganizacionId
    {
        get; set;
    }
    public bool AgruparUsuarios
    {
        get; set;
    }
    public string? Busqueda
    {
        get; set;
    }
    public string? Rol
    {
        get; set;
    }
    public bool? Activa
    {
        get; set;
    }
    public bool? UsuarioActivo
    {
        get; set;
    }
}
public sealed record GestionUsuarioItem(Guid UsuarioId, Guid OrganizacionId, string Organizacion, string NombreCompleto, string? Email, string Rol, string Permisos, bool Activa, bool UsuarioActivo, bool EmailConfirmado, string? Telefono, string? Version, DatosPersonalesDto? DatosPersonales = null, bool ActivacionAdministrativa = false, bool CambioContrasenaPendiente = false, bool OrganizacionActiva = true, GestionUsuarioItem[]? Membresias = null, Guid? OrganizacionOrigenId = null, bool SuspendidoPorOrganizacion = false, byte[]? MembresiaVersion = null);
public sealed record ResultadoLoteUsuariosDto(int Procesados, int Omitidos);
public sealed record MembresiaSeleccionDto(Guid OrganizacionId, Guid UsuarioId, byte[]? MembresiaVersion = null);
[JsonUnmappedMemberHandlingAttribute(JsonUnmappedMemberHandling.Disallow)]
public sealed record LoteMembresiasDto([param: Required, MinLength(1), MaxLength(100)] MembresiaSeleccionDto[] Seleccion, Guid? DestinoId, bool? Activa, [param: Required, StringLength(500)] string Motivo);
[JsonUnmappedMemberHandlingAttribute(JsonUnmappedMemberHandling.Disallow)]
public sealed class EditarCuentaDto : IValidatableObject
{
    private readonly HashSet<string> _present = new();
    private string? _nombreCompleto;
    private string? _telefono;
    private DatosPersonalesDto? _datosPersonales;
    [StringLength(180)]
    public string? NombreCompleto
    {
        get => _nombreCompleto; set => PatchFields.Set(_present, ref _nombreCompleto, value);
    }
    [StringLength(30)]
    public string? Telefono
    {
        get => _telefono; set => PatchFields.Set(_present, ref _telefono, value);
    }
    [Required] public string Version { get; set; } = string.Empty;
    public DatosPersonalesDto? DatosPersonales
    {
        get => _datosPersonales; set => PatchFields.Set(_present, ref _datosPersonales, value);
    }
    public bool Has(string name) => _present.Contains(name);
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var error in PatchFields.Validate(_present, (nameof(NombreCompleto), NombreCompleto)))
            yield return error;
        if (Has(nameof(DatosPersonales)) && DatosPersonales is null)
            yield return new ValidationResult("Los datos personales no pueden eliminarse.", new[] { nameof(DatosPersonales) });
    }
}
[JsonUnmappedMemberHandlingAttribute(JsonUnmappedMemberHandling.Disallow)]
public sealed record EstadoCuentasDto([param: Required, MinLength(1), MaxLength(100)] Guid[] Usuarios, bool Activo, [param: Required, StringLength(500)] string Motivo, Dictionary<Guid, string>? Versiones = null);
public sealed class DestinosListDto : ListRequestDto
{
    public Guid? Id
    {
        get; set;
    }
    public string? Nombre
    {
        get; set;
    }
    public bool SoloActivas { get; set; } = true;
}
public sealed record DestinoItem(Guid Id, string Nombre);

[JsonUnmappedMemberHandlingAttribute(JsonUnmappedMemberHandling.Disallow)]
public sealed record EditarAccesoDto([param: Required] CambiarMiembroDto Cambios, [param: Required] string RolAnterior, [param: Required(AllowEmptyStrings = true)] string PermisosAnteriores, bool ActivaAnterior);
