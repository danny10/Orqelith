using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using OrqelithCommon.Dto;
using OrqelithAuth.Modules.Users.Dto;

namespace OrqelithAuth.Modules.Organizaciones.Dto;

public sealed record AltaMiembroDto([param: Required] AltaUsuarioOrganizacionDto Usuario,
    [param: Required] string Rol, string[]? Permisos);
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed class CambiarMiembroDto : IValidatableObject
{
    private readonly HashSet<string> _present = new();
    private string? _rol;
    private string[]? _permisos;
    private bool? _activa;
    public CambiarMiembroDto()
    {
    }
    public CambiarMiembroDto(string rol, string[]? permisos, bool activa, byte[]? membresiaVersion = null)
    {
        Rol = rol;
        Permisos = permisos;
        Activa = activa;
        MembresiaVersion = membresiaVersion;
    }
    [StringLength(40)]
    public string? Rol
    {
        get => _rol; set => PatchFields.Set(_present, ref _rol, value);
    }
    public string[]? Permisos
    {
        get => _permisos; set => PatchFields.Set(_present, ref _permisos, value);
    }
    public bool? Activa
    {
        get => _activa; set => PatchFields.Set(_present, ref _activa, value);
    }
    [Required, MinLength(8), MaxLength(8)]
    public byte[]? MembresiaVersion
    {
        get; set;
    }
    public bool Has(string name) => _present.Contains(name);
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var error in PatchFields.Validate(_present, (nameof(Rol), Rol)))
            yield return error;
        if (Has(nameof(Activa)) && !Activa.HasValue)
            yield return new ValidationResult("Estado obligatorio cuando se envía.", new[] { nameof(Activa) });
    }
}
public sealed class MiembrosListRequestDto : ListRequestDto
{
    public Guid? UsuarioId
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
}

public sealed record MiembroItem(Guid UsuarioId, string NombreCompleto, string? Email, string Rol,
    string Permisos, bool Activa, bool UsuarioActivo, bool EmailConfirmado, bool OrganizacionActiva = true, byte[]? MembresiaVersion = null);


public sealed record AltaMiembroResultadoDto(Guid UsuarioId, bool? InvitacionEnviada);
public sealed record InvitacionResultadoDto(bool? InvitacionEnviada);
