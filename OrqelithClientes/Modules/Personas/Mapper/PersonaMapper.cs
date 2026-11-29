using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Mapper;

public static class PersonaMapper
{
    public static Persona ToEntity(CreatePersonaDto dto) => new()
    {
        TipoPersona = dto.TipoPersona,
        TipoDocumento = dto.TipoDocumento.Trim().ToUpperInvariant(),
        NumeroDocumento = dto.NumeroDocumento.Trim(),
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

    public static PersonaResponseDto ToResponse(Persona p) => new()
    {
        Id = p.Id,
        RowVersion = p.RowVersion,
        TipoPersona = p.TipoPersona,
        TipoDocumento = p.TipoDocumento,
        NumeroDocumento = p.NumeroDocumento,
        NombreDisplay = p.TipoPersona == TipoPersona.Juridica ? p.RazonSocial ?? string.Empty : $"{p.Nombres} {p.Apellidos}".Trim(),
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
