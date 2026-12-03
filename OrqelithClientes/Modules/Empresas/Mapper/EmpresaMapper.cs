using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Mapper;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Empresas.Mapper;

public static class EmpresaMapper
{
    public static (Persona Persona, Empresa Empresa) ToEntities(CrearEmpresaDto dto)
    {
        var persona = new Persona
        {
            TipoPersona = TipoPersona.Juridica,
            TipoDocumento = DocumentIdentity.NormalizeType(dto.TipoDocumento),
            NumeroDocumento = DocumentIdentity.NormalizeNumber(dto.NumeroDocumento),
            RazonSocial = dto.RazonSocial.Trim(),
            Email = dto.Email.Trim(),
            Telefono = dto.Telefono?.Trim(),
            Direccion = dto.Direccion?.Trim(),
            Ciudad = dto.Ciudad?.Trim(),
            Departamento = dto.Departamento?.Trim(),
            Pais = dto.Pais.Trim(),
            Activo = true
        };
        var empresa = new Empresa
        {
            PersonaId = persona.Id,
            Persona = persona,
            NombreComercial = dto.NombreComercial?.Trim(),
            RepresentanteLegal = dto.RepresentanteLegal?.Trim(),
            ActividadEconomicaCiiu = dto.ActividadEconomicaCiiu?.Trim(),
            MatriculaMercantil = dto.MatriculaMercantil?.Trim(),
            DigitoVerificacion = dto.DigitoVerificacion?.Trim()
        };
        return (persona, empresa);
    }

    public static void ApplyPatch(Persona persona, Empresa empresa, ActualizarEmpresaDto dto)
    {
        if (dto.Has(nameof(dto.RazonSocial)))
            persona.RazonSocial = dto.RazonSocial!.Trim();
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
        if (dto.Has(nameof(dto.NombreComercial)))
            empresa.NombreComercial = dto.NombreComercial?.Trim();
        if (dto.Has(nameof(dto.RepresentanteLegal)))
            empresa.RepresentanteLegal = dto.RepresentanteLegal?.Trim();
        if (dto.Has(nameof(dto.ActividadEconomicaCiiu)))
            empresa.ActividadEconomicaCiiu = dto.ActividadEconomicaCiiu?.Trim();
        if (dto.Has(nameof(dto.MatriculaMercantil)))
            empresa.MatriculaMercantil = dto.MatriculaMercantil?.Trim();
        if (dto.Has(nameof(dto.DigitoVerificacion)))
            empresa.DigitoVerificacion = dto.DigitoVerificacion?.Trim();
    }

    public static EmpresaResponseDto ToResponse(Persona persona, Empresa? empresa)
    {
        var p = PersonaMapper.ToResponse(persona);
        return new EmpresaResponseDto
        {
            Id = p.Id,
            RowVersion = p.RowVersion,
            EmpresaRowVersion = empresa?.RowVersion,
            TipoPersona = p.TipoPersona,
            TipoDocumento = p.TipoDocumento,
            NumeroDocumento = p.NumeroDocumento,
            NombreDisplay = p.NombreDisplay,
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
            FechaCreacionUtc = p.FechaCreacionUtc,
            NombreComercial = empresa?.NombreComercial,
            RepresentanteLegal = empresa?.RepresentanteLegal,
            ActividadEconomicaCiiu = empresa?.ActividadEconomicaCiiu,
            MatriculaMercantil = empresa?.MatriculaMercantil,
            DigitoVerificacion = empresa?.DigitoVerificacion
        };
    }
}
