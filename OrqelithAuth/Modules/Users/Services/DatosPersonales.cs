using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
namespace OrqelithAuth.Modules.Users.Services;

public static class DatosPersonales
{
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    public static void Validate(DatosPersonalesDto dto) => Validate(dto, TimeProvider.System);
    public static void Validate(DatosPersonalesDto dto, TimeProvider? clock)
    {
        var errors = new List<ValidationResult>();
        var context = new ValidationContext(dto);
        context.InitializeServiceProvider(type => type == typeof(TimeProvider) ? clock ?? TimeProvider.System : null);
        if (!Validator.TryValidateObject(dto, context, errors, true))
            throw new BusinessException(string.Join(" | ", errors.Select(e => e.ErrorMessage)));
    }
    public static void Apply(Usuario user, DatosPersonalesDto dto) => Apply(user, dto, TimeProvider.System);
    public static void Apply(Usuario user, DatosPersonalesDto dto, TimeProvider? clock)
    {
        Validate(dto, clock);
        if (user.PaisResidencia != Clean(dto.PaisResidencia) || user.Departamento != Clean(dto.Departamento) || user.Ciudad != Clean(dto.Ciudad))
            OrqelithAuth.Core.RegistrationGeography.Validate(Clean(dto.PaisResidencia), Clean(dto.Departamento), Clean(dto.Ciudad));
        user.PrimerNombre = Clean(dto.PrimerNombre);
        user.SegundoNombre = Clean(dto.SegundoNombre);
        user.PrimerApellido = Clean(dto.PrimerApellido);
        user.SegundoApellido = Clean(dto.SegundoApellido);
        user.PaisDocumento = Clean(dto.PaisDocumento);
        user.TipoDocumento = Clean(dto.TipoDocumento);
        user.NumeroDocumento = DatosPersonalesDto.NormalizeDocument(dto.NumeroDocumento);
        user.Sexo = Clean(dto.Sexo);
        user.FechaNacimiento = dto.FechaNacimiento;
        user.PaisResidencia = Clean(dto.PaisResidencia);
        user.Departamento = Clean(dto.Departamento);
        user.Ciudad = Clean(dto.Ciudad);
        user.Direccion = Clean(dto.Direccion);
        user.NombreCompleto = dto.FullName();
        var phone = Clean(dto.Telefono);
        if (user.PhoneNumber != phone)
        {
            user.PhoneNumber = phone;
            user.PhoneNumberConfirmed = false;
        }
    }
    public static DatosPersonalesDto Read(Usuario user) => new()
    {
        PrimerNombre = user.PrimerNombre,
        SegundoNombre = user.SegundoNombre,
        PrimerApellido = user.PrimerApellido,
        SegundoApellido = user.SegundoApellido,
        PaisDocumento = user.PaisDocumento,
        TipoDocumento = user.TipoDocumento,
        NumeroDocumento = user.NumeroDocumento,
        Sexo = user.Sexo,
        FechaNacimiento = user.FechaNacimiento,
        PaisResidencia = user.PaisResidencia,
        Departamento = user.Departamento,
        Ciudad = user.Ciudad,
        Direccion = user.Direccion,
        Telefono = user.PhoneNumber
    };
}
