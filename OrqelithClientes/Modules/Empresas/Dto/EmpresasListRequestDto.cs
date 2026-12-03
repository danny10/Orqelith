using System;
using OrqelithCommon.Dto;

namespace OrqelithClientes.Modules.Empresas.Dto;

public sealed class EmpresasListRequestDto : ListRequestDto
{
    public Guid? Id
    {
        get; set;
    }
    public string? Texto
    {
        get; set;
    }
    public string? NumeroDocumento
    {
        get; set;
    }
    public string? TipoDocumento
    {
        get; set;
    }
    public string? Email
    {
        get; set;
    }
    public bool? Activo
    {
        get; set;
    }
}
