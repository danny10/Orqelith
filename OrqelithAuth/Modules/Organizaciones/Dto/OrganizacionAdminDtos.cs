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
public sealed record AltaOrganizacionDto([param: Required] DatosOrganizacionDto Datos,
    [param: Required, MinLength(1), MaxLength(50)] AltaUsuarioOrganizacionDto[] Administradores, bool Activa = true);
public sealed record AdministradorCreadoDto(Guid UsuarioId, bool? InvitacionEnviada);
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed class DatosOrganizacionPatchDto : IValidatableObject
{
    private readonly HashSet<string> _present = new();
    public bool Has(string name) => _present.Contains(name);
    private string? _nombre;
    [StringLength(180)]
    public string? Nombre
    {
        get => _nombre; set => PatchFields.Set(_present, ref _nombre, value);
    }
    private string? _razonSocial;
    [StringLength(250)]
    public string? RazonSocial
    {
        get => _razonSocial; set => PatchFields.Set(_present, ref _razonSocial, value);
    }
    private string? _nombreComercial;
    [StringLength(180)]
    public string? NombreComercial
    {
        get => _nombreComercial; set => PatchFields.Set(_present, ref _nombreComercial, value);
    }
    private string? _tipoIdentificacion;
    [StringLength(20)]
    public string? TipoIdentificacion
    {
        get => _tipoIdentificacion; set => PatchFields.Set(_present, ref _tipoIdentificacion, value);
    }
    private string? _numeroIdentificacion;
    [StringLength(50)]
    public string? NumeroIdentificacion
    {
        get => _numeroIdentificacion; set => PatchFields.Set(_present, ref _numeroIdentificacion, value);
    }
    private string? _correoCorporativo;
    [EmailAddress, StringLength(256)]
    public string? CorreoCorporativo
    {
        get => _correoCorporativo; set => PatchFields.Set(_present, ref _correoCorporativo, value);
    }
    private string? _telefono;
    [StringLength(30)]
    public string? Telefono
    {
        get => _telefono; set => PatchFields.Set(_present, ref _telefono, value);
    }
    private string? _sitioWeb;
    [StringLength(500)]
    public string? SitioWeb
    {
        get => _sitioWeb; set => PatchFields.Set(_present, ref _sitioWeb, value);
    }
    private string? _pais;
    [StringLength(2)]
    public string? Pais
    {
        get => _pais; set => PatchFields.Set(_present, ref _pais, value);
    }
    private string? _departamento;
    [StringLength(100)]
    public string? Departamento
    {
        get => _departamento; set => PatchFields.Set(_present, ref _departamento, value);
    }
    private string? _ciudad;
    [StringLength(100)]
    public string? Ciudad
    {
        get => _ciudad; set => PatchFields.Set(_present, ref _ciudad, value);
    }
    private string? _direccion;
    [StringLength(250)]
    public string? Direccion
    {
        get => _direccion; set => PatchFields.Set(_present, ref _direccion, value);
    }
    private string? _codigoPostal;
    [StringLength(20)]
    public string? CodigoPostal
    {
        get => _codigoPostal; set => PatchFields.Set(_present, ref _codigoPostal, value);
    }
    private string? _representanteLegal;
    [StringLength(180)]
    public string? RepresentanteLegal
    {
        get => _representanteLegal; set => PatchFields.Set(_present, ref _representanteLegal, value);
    }
    private string? _logotipoUrl;
    [StringLength(500)]
    public string? LogotipoUrl
    {
        get => _logotipoUrl; set => PatchFields.Set(_present, ref _logotipoUrl, value);
    }
    private string? _moneda;
    [StringLength(3)]
    public string? Moneda
    {
        get => _moneda; set => PatchFields.Set(_present, ref _moneda, value);
    }
    private string? _zonaHoraria;
    [StringLength(100)]
    public string? ZonaHoraria
    {
        get => _zonaHoraria; set => PatchFields.Set(_present, ref _zonaHoraria, value);
    }
    private string? _idioma;
    [StringLength(10)]
    public string? Idioma
    {
        get => _idioma; set => PatchFields.Set(_present, ref _idioma, value);
    }
    public IEnumerable<ValidationResult> Validate(ValidationContext context) => PatchFields.Validate(_present, (nameof(Nombre), Nombre));
}
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed record ActualizarOrganizacionDto([param: Required] DatosOrganizacionPatchDto Datos,
    [param: Required] string RowVersion);
public sealed record EstadoOrganizacionDto(bool Activa,
    [param: Required, StringLength(500)] string Motivo, [param: Required] string RowVersion);
public sealed record OrganizacionItem(Guid Id, string Nombre, bool Activa, string? RazonSocial,
    string? NumeroIdentificacion, string? CorreoCorporativo, string? Ciudad, string? Pais,
    string? Moneda, DateTimeOffset CreadaUtc, DateTimeOffset? ActualizadaUtc, int Usuarios, byte[] RowVersion);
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
public sealed record OrganizacionSeleccionDto(Guid Id, [param: Required] string RowVersion);
[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed record LoteOrganizacionesDto([param: Required, MinLength(1), MaxLength(100)] OrganizacionSeleccionDto[] Seleccion, bool Activa, [param: StringLength(500)] string? Motivo = null);
public sealed record ImpactoOrganizacionesDto(int Organizaciones, int UsuariosAfectados, int CuentasDesactivadas, int CuentasConAcceso, int CuentasReactivadas);
public sealed record LoteOrganizacionesResultadoDto(ImpactoOrganizacionesDto Impacto, int SesionesRevocadas, IReadOnlyList<OrganizacionAdministrativaDto> Organizaciones);
