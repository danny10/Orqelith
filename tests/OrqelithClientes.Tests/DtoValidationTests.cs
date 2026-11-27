using System.ComponentModel.DataAnnotations;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Personas.Dto;
using Xunit;

namespace OrqelithClientes.Tests;

public class DtoValidationTests
{
    private static List<ValidationResult> Errores(object dto)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void CrearEmpresa_DigitoVerificacionNoNumerico_EsInvalido()
    {
        var dto = new CrearEmpresaDto
        {
            RazonSocial = "Demo SAS",
            NumeroDocumento = "901123",
            Email = "contacto@test.local",
            DigitoVerificacion = "A"
        };
        Assert.NotEmpty(Errores(dto));
    }

    [Fact]
    public void CrearPersona_EmailInvalido_EsRechazadoPorDataAnnotations()
    {
        var dto = new CreatePersonaDto
        {
            TipoDocumento = "CC",
            NumeroDocumento = "1000",
            Nombres = "Ana",
            Apellidos = "López",
            Email = "sin-arroba"
        };
        Assert.Contains(Errores(dto), x => x.MemberNames.Contains(nameof(CreatePersonaDto.Email)));
    }
}
