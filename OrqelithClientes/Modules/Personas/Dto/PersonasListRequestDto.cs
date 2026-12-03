using System;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Dto;

namespace OrqelithClientes.Modules.Personas.Dto;

public sealed class PersonasListRequestDto : ListRequestDto
{
    public Guid? Id
    {
        get; set;
    }
    public string? Texto
    {
        get; set;
    }
    public TipoPersona? Tipo
    {
        get; set;
    }
    public string? TipoDocumento
    {
        get; set;
    }
    public string? NumeroDocumento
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
