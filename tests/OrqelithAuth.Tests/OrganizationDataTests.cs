using System;
using System.Text.Json;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class OrganizationDataTests
{
    [Fact]
    public void NormalizaIdentificacionYNoExponeDatosAdministrativosAlOperador()
    {
        var org = new Organizacion();
        OrganizacionDatos.Apply(org, new DatosOrganizacionDto
        {
            Nombre = " Demo ",
            Pais = "co",
            TipoIdentificacion = "nit",
            NumeroIdentificacion = "900.123-4",
            RazonSocial = "Razón de prueba",
            RepresentanteLegal = "Persona de prueba",
            Moneda = "cop"
        });
        Assert.Equal("Demo", org.Nombre);
        Assert.Equal("9001234", org.NumeroIdentificacion);
        Assert.Equal("CO", org.Pais);
        Assert.Equal("COP", org.Moneda);
        using var readOnly = JsonDocument.Parse(JsonSerializer.Serialize(OrganizacionDatos.Public(org)));
        Assert.False(readOnly.RootElement.TryGetProperty("NumeroIdentificacion", out _));
        Assert.False(readOnly.RootElement.TryGetProperty("RepresentanteLegal", out _));
        Assert.False(readOnly.RootElement.TryGetProperty("RowVersion", out _));
    }
    [Fact]
    public void TypedDetail_OnlyAdministrativeProjectionContainsRestrictedFields()
    {
        var org = new Organizacion
        {
            Nombre = "Demo",
            NumeroIdentificacion = "123"
        };
        var admin = JsonSerializer.Serialize(new OrganizacionDetalleDto(OrganizacionDatos.Administrative(org), true));
        var viewer = JsonSerializer.Serialize(new OrganizacionDetalleDto(OrganizacionDatos.Public(org), false));
        Assert.Contains("NumeroIdentificacion", admin);
        Assert.DoesNotContain("NumeroIdentificacion", viewer);
    }
    [Fact]
    public void IdentificacionSinPaisYUrlNoSeguraSeRechazan()
    {
        Assert.Throws<BusinessException>(() => OrganizacionDatos.Apply(new Organizacion(), new DatosOrganizacionDto
        {
            Nombre = "Demo",
            NumeroIdentificacion = "123"
        }));
        Assert.Throws<BusinessException>(() => OrganizacionDatos.Apply(new Organizacion(), new DatosOrganizacionDto
        {
            Nombre = "Demo",
            SitioWeb = "javascript:alert(1)"
        }));
    }
    [Fact]
    public void AuditoriaDetectaCambiosNoVersionTecnica()
    {
        Assert.Equal("Nombre", OrganizacionDatos.Changed("{\"Nombre\":\"A\",\"RowVersion\":\"A\"}", "{\"Nombre\":\"B\",\"RowVersion\":\"B\"}"));
    }
}
