using System;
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
            TipoDocumento = dto.TipoDocumento.Trim().ToUpperInvariant(),
            NumeroDocumento = dto.NumeroDocumento.Trim(),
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
