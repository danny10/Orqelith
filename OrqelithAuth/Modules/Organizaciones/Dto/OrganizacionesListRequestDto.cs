using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Organizaciones.Dto;
public sealed class OrganizacionesListRequestDto : ListRequestDto
{
    public OrganizacionesListRequestDto() => OrdenDireccion = "asc";
    public string? Nombre { get; set; }
    public bool? Activa { get; set; }
}
public sealed class MisOrganizacionesListRequestDto : ListRequestDto
{
    public MisOrganizacionesListRequestDto() => OrdenDireccion = "asc";
    public string? Nombre { get; set; }
    public string? Rol { get; set; }
}
