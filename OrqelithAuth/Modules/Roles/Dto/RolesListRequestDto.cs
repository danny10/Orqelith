using System;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Roles.Dto;

public sealed class RolesListRequestDto : ListRequestDto
{
    public RolesListRequestDto() => OrdenDireccion = "asc";
    public Guid? Id
    {
        get; set;
    }
    public string? Nombre
    {
        get; set;
    }
}
