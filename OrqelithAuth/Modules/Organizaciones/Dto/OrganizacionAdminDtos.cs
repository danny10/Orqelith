using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using OrqelithCommon.Dto;
using OrqelithAuth.Modules.Users.Dto;

namespace OrqelithAuth.Modules.Organizaciones.Dto;

public sealed class DatosOrganizacionDto
{
    [Required, StringLength(180)] public string Nombre { get; set; } = "";
    [StringLength(250)]
    public string? RazonSocial
    {
        get; set;
    }
    [StringLength(180)]
    public string? NombreComercial
    {
        get; set;
    }
    [StringLength(20)]
    public string? TipoIdentificacion
    {
        get; set;
    }
    [StringLength(50)]
    public string? NumeroIdentificacion
    {
        get; set;
    }
    [EmailAddress, StringLength(256)]
    public string? CorreoCorporativo
    {
        get; set;
    }
    [StringLength(30)]
    public string? Telefono
    {
        get; set;
    }
    [StringLength(500)]
    public string? SitioWeb
    {
        get; set;
    }
    [StringLength(2)]
    public string? Pais
    {
        get; set;
    }
    [StringLength(100)]
    public string? Departamento
    {
        get; set;
    }
    [StringLength(100)]
    public string? Ciudad
    {
        get; set;
    }
    [StringLength(250)]
    public string? Direccion
    {
        get; set;
    }
    [StringLength(20)]
    public string? CodigoPostal
    {
        get; set;
    }
    [StringLength(180)]
    public string? RepresentanteLegal
    {
        get; set;
    }
    [StringLength(500)]
    public string? LogotipoUrl
    {
        get; set;
    }
    [StringLength(3)]
    public string? Moneda
    {
        get; set;
    }
    [StringLength(100)]
    public string? ZonaHoraria
    {
        get; set;
    }
    [StringLength(10)]
    public string? Idioma
    {
        get; set;
    }
}
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed class AltaUsuarioOrganizacionDto : IValidatableObject
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [StringLength(180)]
    public string? NombreCompleto
    {
        get; set;
    }
    // Usuario nuevo: contraseña elegida por el administrador o invitación sin contraseña.
    [StringLength(128, MinimumLength = 12)]
    public string? Password
    {
        get; set;
    }
    public DatosPersonalesDto? DatosPersonales
    {
        get; set;
    }
    [StringLength(128)]
    public string? ConfirmarPassword
    {
        get; set;
    }
    public bool VincularExistente
    {
        get; set;
    }
    public bool EnviarInvitacion { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (VincularExistente && (NombreCompleto is not null || Password is not null || ConfirmarPassword is not null || DatosPersonales is not null || EnviarInvitacion))
            yield return new ValidationResult("Para vincular una cuenta existente solo se admite su correo, sin nombre, contraseña ni invitación.",
                new[] {
nameof(NombreCompleto),
nameof(Password),
nameof(EnviarInvitacion)
});
        if (!VincularExistente)
        {
            if (DatosPersonales is null)
                yield return new ValidationResult("Completa los datos personales.", [nameof(DatosPersonales)]);
            if (Password is null && !EnviarInvitacion)
                yield return new ValidationResult("La contraseña es obligatoria sin invitación.", [nameof(Password)]);
            if (!string.Equals(Password, ConfirmarPassword, StringComparison.Ordinal))
                yield return new ValidationResult("Las contraseñas no coinciden.", [nameof(ConfirmarPassword)]);
        }
    }
}
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed record AltaOrganizacionDto([param: Required] DatosOrganizacionDto Datos,
    [param: Required, MinLength(1), MaxLength(50)] AltaUsuarioOrganizacionDto[] Administradores, bool Activa = true);
public sealed record AdministradorCreadoDto(Guid UsuarioId, bool? InvitacionEnviada);
public sealed record ActualizarOrganizacionDto([param: Required] DatosOrganizacionDto Datos,
    [param: Required] string RowVersion);
public sealed record EstadoOrganizacionDto(bool Activa,
    [param: Required, StringLength(500)] string Motivo, [param: Required] string RowVersion);
public sealed record AltaMiembroDto([param: Required] AltaUsuarioOrganizacionDto Usuario,
    [param: Required] string Rol, string[]? Permisos);
public sealed record CambiarMiembroDto([param: Required] string Rol, string[]? Permisos, bool Activa, byte[]? MembresiaVersion = null);
public sealed class MiembrosListRequestDto : ListRequestDto
{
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
public sealed record OrganizacionItem(Guid Id, string Nombre, bool Activa, string? RazonSocial,
    string? NumeroIdentificacion, string? CorreoCorporativo, string? Ciudad, string? Pais,
    string? Moneda, DateTimeOffset CreadaUtc, DateTimeOffset? ActualizadaUtc, int Usuarios, byte[] RowVersion);
public sealed record MiembroItem(Guid UsuarioId, string NombreCompleto, string? Email, string Rol,
    string Permisos, bool Activa, bool UsuarioActivo, bool EmailConfirmado, bool OrganizacionActiva = true, byte[]? MembresiaVersion = null);

[System.Text.Json.Serialization.JsonDerivedType(typeof(OrganizacionAdministrativaDto))]
public record OrganizacionPublicaDto(Guid Id, string Nombre, bool Activa, string? NombreComercial,
    string? CorreoCorporativo, string? Telefono, string? SitioWeb, string? Pais, string? Departamento,
    string? Ciudad, string? Direccion, string? CodigoPostal, string? LogotipoUrl, string? Moneda,
    string? ZonaHoraria, string? Idioma);
public sealed record OrganizacionAdministrativaDto(Guid Id, string Nombre, bool Activa, string? NombreComercial,
    string? CorreoCorporativo, string? Telefono, string? SitioWeb, string? Pais, string? Departamento,
    string? Ciudad, string? Direccion, string? CodigoPostal, string? LogotipoUrl, string? Moneda,
    string? ZonaHoraria, string? Idioma, string? RazonSocial, string? TipoIdentificacion,
    string? NumeroIdentificacion, string? RepresentanteLegal, DateTimeOffset CreadaUtc,
    DateTimeOffset? ActualizadaUtc, DateTimeOffset? DesactivadaUtc, Guid? DesactivadaPor,
    string? MotivoDesactivacion, byte[] RowVersion) : OrganizacionPublicaDto(Id, Nombre, Activa,
        NombreComercial, CorreoCorporativo, Telefono, SitioWeb, Pais, Departamento, Ciudad, Direccion,
        CodigoPostal, LogotipoUrl, Moneda, ZonaHoraria, Idioma);
public sealed record OrganizacionDetalleDto(OrganizacionPublicaDto Datos, bool PuedeEditar,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] int? OrganizacionesDisponibles = null);
public sealed record OrganizacionEstadoResultadoDto(OrganizacionAdministrativaDto Datos, bool PuedeEditar, int SesionesRevocadas);
public sealed record OrganizacionResumenDto(int Total, int Activas, int Inactivas);
public sealed record OrganizacionPaginaDto(int Pagina, int TamanoPagina, int TotalRegistros, int TotalPaginas,
    System.Collections.Generic.IReadOnlyList<OrganizacionItem> Registros, OrganizacionResumenDto Resumen);
public sealed record AltaOrganizacionResultadoDto(Guid Id, string Nombre, IReadOnlyList<AdministradorCreadoDto> Administradores, bool? InvitacionEnviada);
public sealed record AltaMiembroResultadoDto(Guid UsuarioId, bool? InvitacionEnviada);
public sealed record InvitacionResultadoDto(bool? InvitacionEnviada);

public sealed record OrganizacionSeleccionDto(Guid Id, [param: Required] string RowVersion);
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed record LoteOrganizacionesDto([param: Required, MinLength(1), MaxLength(100)] OrganizacionSeleccionDto[] Seleccion, bool Activa, [param: StringLength(500)] string? Motivo = null);
public sealed record ImpactoOrganizacionesDto(int Organizaciones, int UsuariosAfectados, int CuentasDesactivadas, int CuentasConAcceso, int CuentasReactivadas);
public sealed record LoteOrganizacionesResultadoDto(ImpactoOrganizacionesDto Impacto, int SesionesRevocadas, IReadOnlyList<OrganizacionAdministrativaDto> Organizaciones);
