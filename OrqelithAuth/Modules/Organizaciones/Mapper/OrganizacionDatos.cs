using System;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Organizaciones.Services;

public static class OrganizacionDatos
{
    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    private static string? Code(string? s) => Clean(s)?.ToUpperInvariant();
    private static string? Url(string? s)
    {
        s = Clean(s);
        if (s != null && (!Uri.TryCreate(s, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(url.UserInfo)))
            throw new BusinessException("La URL debe ser HTTPS y no contener credenciales.");
        return s;
    }
    public static void ValidateCreation(DatosOrganizacionDto d)
    {
        if (string.IsNullOrWhiteSpace(d.RazonSocial) || string.IsNullOrWhiteSpace(d.NumeroIdentificacion) || !RegistrationCatalogs.IsCountry(Code(d.Pais)) || !RegistrationCatalogs.IsCompanyDocument(Code(d.TipoIdentificacion)))
            throw new BusinessException("Razón social, país, tipo y número de identificación de la empresa son obligatorios y deben ser válidos.");
    }
    public static DatosOrganizacionDto Merge(Organizacion current, DatosOrganizacionPatchDto patch) => new()
    {
        Nombre = patch.Has(nameof(patch.Nombre)) ? patch.Nombre ?? throw new BusinessException("Nombre obligatorio.") : current.Nombre,
        RazonSocial = patch.Has(nameof(patch.RazonSocial)) ? patch.RazonSocial : current.RazonSocial,
        NombreComercial = patch.Has(nameof(patch.NombreComercial)) ? patch.NombreComercial : current.NombreComercial,
        TipoIdentificacion = patch.Has(nameof(patch.TipoIdentificacion)) ? patch.TipoIdentificacion : current.TipoIdentificacion,
        NumeroIdentificacion = patch.Has(nameof(patch.NumeroIdentificacion)) ? patch.NumeroIdentificacion : current.NumeroIdentificacion,
        CorreoCorporativo = patch.Has(nameof(patch.CorreoCorporativo)) ? patch.CorreoCorporativo : current.CorreoCorporativo,
        Telefono = patch.Has(nameof(patch.Telefono)) ? patch.Telefono : current.Telefono,
        SitioWeb = patch.Has(nameof(patch.SitioWeb)) ? patch.SitioWeb : current.SitioWeb,
        Pais = patch.Has(nameof(patch.Pais)) ? patch.Pais : current.Pais,
        Departamento = patch.Has(nameof(patch.Departamento)) ? patch.Departamento : current.Departamento,
        Ciudad = patch.Has(nameof(patch.Ciudad)) ? patch.Ciudad : current.Ciudad,
        Direccion = patch.Has(nameof(patch.Direccion)) ? patch.Direccion : current.Direccion,
        CodigoPostal = patch.Has(nameof(patch.CodigoPostal)) ? patch.CodigoPostal : current.CodigoPostal,
        RepresentanteLegal = patch.Has(nameof(patch.RepresentanteLegal)) ? patch.RepresentanteLegal : current.RepresentanteLegal,
        LogotipoUrl = patch.Has(nameof(patch.LogotipoUrl)) ? patch.LogotipoUrl : current.LogotipoUrl,
        Moneda = patch.Has(nameof(patch.Moneda)) ? patch.Moneda : current.Moneda,
        ZonaHoraria = patch.Has(nameof(patch.ZonaHoraria)) ? patch.ZonaHoraria : current.ZonaHoraria,
        Idioma = patch.Has(nameof(patch.Idioma)) ? patch.Idioma : current.Idioma
    };

    public static void Apply(Organizacion e, DatosOrganizacionDto d)
    {
        if (e.Pais != Code(d.Pais) || e.Departamento != Clean(d.Departamento) || e.Ciudad != Clean(d.Ciudad))
            RegistrationGeography.Validate(Code(d.Pais), Clean(d.Departamento), Clean(d.Ciudad));
        e.Nombre = Clean(d.Nombre) ?? throw new BusinessException("Nombre obligatorio.");
        e.RazonSocial = Clean(d.RazonSocial);
        e.NombreComercial = Clean(d.NombreComercial);
        e.Pais = Code(d.Pais);
        e.TipoIdentificacion = Code(d.TipoIdentificacion);
        var numero = Clean(d.NumeroIdentificacion);
        e.NumeroIdentificacion = numero is null ? null : Regex.Replace(numero.ToUpperInvariant(), @"[\s.\-]", "");
        if (e.NumeroIdentificacion != null && (!Regex.IsMatch(e.NumeroIdentificacion, @"^[A-Z0-9]+$") || e.Pais is null || e.TipoIdentificacion is null))
            throw new BusinessException("La identificación requiere país, tipo y número válido.");
        if (e.Pais != null && !Regex.IsMatch(e.Pais, "^[A-Z]{2}$"))
            throw new BusinessException("País: código de dos letras.");
        e.Moneda = Code(d.Moneda);
        if (e.Moneda != null && !Regex.IsMatch(e.Moneda, "^[A-Z]{3}$"))
            throw new BusinessException("Moneda: código de tres letras.");
        e.ZonaHoraria = Clean(d.ZonaHoraria);
        if (e.ZonaHoraria != null && !TimeZoneInfo.TryFindSystemTimeZoneById(e.ZonaHoraria, out _))
            throw new BusinessException("Zona horaria inválida.");
        e.Idioma = Clean(d.Idioma);
        if (e.Idioma != null && !Regex.IsMatch(e.Idioma, @"^[a-zA-Z]{2,3}(-[a-zA-Z]{2,4})?$"))
            throw new BusinessException("Idioma inválido.");
        e.CorreoCorporativo = Clean(d.CorreoCorporativo);
        e.Telefono = Clean(d.Telefono);
        e.SitioWeb = Url(d.SitioWeb);
        e.LogotipoUrl = Url(d.LogotipoUrl);
        e.Departamento = Clean(d.Departamento);
        e.Ciudad = Clean(d.Ciudad);
        e.Direccion = Clean(d.Direccion);
        e.CodigoPostal = Clean(d.CodigoPostal);
        e.RepresentanteLegal = Clean(d.RepresentanteLegal);
    }
    public static OrganizacionPublicaDto Public(Organizacion e) => new(e.Id, e.Nombre, e.Activa, e.NombreComercial,
        e.CorreoCorporativo, e.Telefono, e.SitioWeb, e.Pais, e.Departamento, e.Ciudad, e.Direccion,
        e.CodigoPostal, e.LogotipoUrl, e.Moneda, e.ZonaHoraria, e.Idioma);
    public static OrganizacionAdministrativaDto Administrative(Organizacion e) => new(e.Id, e.Nombre, e.Activa,
        e.NombreComercial, e.CorreoCorporativo, e.Telefono, e.SitioWeb, e.Pais, e.Departamento, e.Ciudad,
        e.Direccion, e.CodigoPostal, e.LogotipoUrl, e.Moneda, e.ZonaHoraria, e.Idioma, e.RazonSocial,
        e.TipoIdentificacion, e.NumeroIdentificacion, e.RepresentanteLegal, e.CreadaUtc, e.ActualizadaUtc,
        e.DesactivadaUtc, e.DesactivadaPor, e.MotivoDesactivacion, e.RowVersion);
    public static string Changed(string? before, string after)
    {
        if (before is null)
            return "";
        using var b = JsonDocument.Parse(before);
        using var a = JsonDocument.Parse(after);
        return string.Join(',', a.RootElement.EnumerateObject().Where(p => p.Name != "RowVersion" &&
            (!b.RootElement.TryGetProperty(p.Name, out var old) || old.GetRawText() != p.Value.GetRawText())).Select(p => p.Name));
    }
}
