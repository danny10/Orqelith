using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Roles.Dto;

public sealed class RolesListRequestDto : ListRequestDto
{
    public RolesListRequestDto() => OrdenDireccion = "asc";
    public string? Nombre
    {
        get; set;
    }
}
