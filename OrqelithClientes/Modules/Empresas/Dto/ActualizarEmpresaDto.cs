using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Dto;

namespace OrqelithClientes.Modules.Empresas.Dto;

/// <summary>Partial update. Omitted fields remain unchanged; explicit null clears only nullable fields.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ActualizarEmpresaDto : IValidatableObject
{
    private readonly HashSet<string> _present = new();
    private string? _razonSocial;
    private string? _email;
    private string? _telefono;
    private string? _direccion;
    private string? _ciudad;
    private string? _departamento;
    private string? _pais;
    private bool _activo;
    private string? _nombreComercial;
    private string? _representanteLegal;
    private string? _actividadEconomicaCiiu;
    private string? _matriculaMercantil;
    private string? _digitoVerificacion;

    [JsonRequired, Required, MinLength(8), MaxLength(8)]
    public byte[]? RowVersion
    {
        get; set;
    }

    // Explicit null represents a legacy company with no detail row.
    [JsonRequired, MinLength(8), MaxLength(8)]
    public byte[]? EmpresaRowVersion
    {
        get; set;
    }

    [StringLength(ClienteFieldLimits.RazonSocial)]
    public string? RazonSocial
    {
        get => _razonSocial;
        set => PatchFields.Set(_present, ref _razonSocial, value);
    }

    [EmailAddress, StringLength(256)]
    public string? Email
    {
        get => _email;
        set => PatchFields.Set(_present, ref _email, value);
    }

    [StringLength(30)]
    public string? Telefono
    {
        get => _telefono;
        set => PatchFields.Set(_present, ref _telefono, value);
    }

    [StringLength(250)]
    public string? Direccion
    {
        get => _direccion;
        set => PatchFields.Set(_present, ref _direccion, value);
    }

    [StringLength(100)]
    public string? Ciudad
    {
        get => _ciudad;
        set => PatchFields.Set(_present, ref _ciudad, value);
    }

    [StringLength(100)]
    public string? Departamento
    {
        get => _departamento;
        set => PatchFields.Set(_present, ref _departamento, value);
    }

    [StringLength(80)]
    public string? Pais
    {
        get => _pais;
        set => PatchFields.Set(_present, ref _pais, value);
    }

    public bool Activo
    {
        get => _activo;
        set => PatchFields.Set(_present, ref _activo, value);
    }

    [StringLength(240)]
    public string? NombreComercial
    {
        get => _nombreComercial;
        set => PatchFields.Set(_present, ref _nombreComercial, value);
    }

    [StringLength(180)]
    public string? RepresentanteLegal
    {
        get => _representanteLegal;
        set => PatchFields.Set(_present, ref _representanteLegal, value);
    }

    [StringLength(10)]
    public string? ActividadEconomicaCiiu
    {
        get => _actividadEconomicaCiiu;
        set => PatchFields.Set(_present, ref _actividadEconomicaCiiu, value);
    }

    [StringLength(50)]
    public string? MatriculaMercantil
    {
        get => _matriculaMercantil;
        set => PatchFields.Set(_present, ref _matriculaMercantil, value);
    }

    [RegularExpression("^[0-9]$", ErrorMessage = "El dígito de verificación debe estar entre 0 y 9.")]
    public string? DigitoVerificacion
    {
        get => _digitoVerificacion;
        set => PatchFields.Set(_present, ref _digitoVerificacion, value);
    }

    public bool Has(string fieldName) => _present.Contains(fieldName);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        PatchFields.Validate(_present, (nameof(Email), Email), (nameof(Pais), Pais), (nameof(RazonSocial), RazonSocial));
}
