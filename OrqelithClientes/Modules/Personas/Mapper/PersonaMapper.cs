using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Mapper;

public static class PersonaMapper
{
    public static Persona ToEntity(CreatePersonaDto dto) => new()
    {
        TipoPersona = dto.TipoPersona,
        TipoDocumento = DocumentIdentity.NormalizeType(dto.TipoDocumento),
        NumeroDocumento = DocumentIdentity.NormalizeNumber(dto.NumeroDocumento),
        Nombres = dto.Nombres?.Trim(),
        Apellidos = dto.Apellidos?.Trim(),
        RazonSocial = dto.RazonSocial?.Trim(),
        Email = dto.Email.Trim(),
        Telefono = dto.Telefono?.Trim(),
        Direccion = dto.Direccion?.Trim(),
        Ciudad = dto.Ciudad?.Trim(),
        Departamento = dto.Departamento?.Trim(),
        Pais = dto.Pais.Trim(),
        Activo = true
    };

    public static void ApplyPatch(Persona persona, UpdatePersonaDto dto)
    {
        if (dto.Has(nameof(dto.Nombres)))
            persona.Nombres = dto.Nombres?.Trim();
        if (dto.Has(nameof(dto.Apellidos)))
            persona.Apellidos = dto.Apellidos?.Trim();
        if (dto.Has(nameof(dto.RazonSocial)))
            persona.RazonSocial = dto.RazonSocial?.Trim();
        if (dto.Has(nameof(dto.Email)))
            persona.Email = dto.Email!.Trim();
        if (dto.Has(nameof(dto.Telefono)))
            persona.Telefono = dto.Telefono?.Trim();
        if (dto.Has(nameof(dto.Direccion)))
            persona.Direccion = dto.Direccion?.Trim();
        if (dto.Has(nameof(dto.Ciudad)))
            persona.Ciudad = dto.Ciudad?.Trim();
        if (dto.Has(nameof(dto.Departamento)))
            persona.Departamento = dto.Departamento?.Trim();
        if (dto.Has(nameof(dto.Pais)))
            persona.Pais = dto.Pais!.Trim();
        if (dto.Has(nameof(dto.Activo)))
            persona.Activo = dto.Activo;
    }

    private static string DisplayName(Persona p) => p.TipoPersona == TipoPersona.Juridica
        ? p.RazonSocial ?? string.Empty : $"{p.Nombres} {p.Apellidos}".Trim();

    public static PersonaSummaryDto ToSummary(Persona p) => new()
    {
        Id = p.Id,
        TipoPersona = p.TipoPersona,
        NombreDisplay = DisplayName(p),
        Activo = p.Activo
    };

    public static PersonaResponseDto ToResponse(Persona p) => new()
    {
        Id = p.Id,
        RowVersion = p.RowVersion,
        TipoPersona = p.TipoPersona,
        TipoDocumento = p.TipoDocumento,
        NumeroDocumento = p.NumeroDocumento,
        NombreDisplay = DisplayName(p),
        Nombres = p.Nombres,
        Apellidos = p.Apellidos,
        RazonSocial = p.RazonSocial,
        Email = p.Email,
        Telefono = p.Telefono,
        Direccion = p.Direccion,
        Ciudad = p.Ciudad,
        Departamento = p.Departamento,
        Pais = p.Pais,
        Activo = p.Activo,
        FechaCreacionUtc = p.FechaCreacionUtc
    };
}
