using System;

namespace OrqelithCommon.Contracts.Clientes;

public sealed class PersonaSummaryDto
{
    public Guid Id
    {
        get; set;
    }
    public TipoPersona TipoPersona
    {
        get; set;
    }
    public string NombreDisplay { get; set; } = string.Empty;
    public bool Activo
    {
        get; set;
    }
}
