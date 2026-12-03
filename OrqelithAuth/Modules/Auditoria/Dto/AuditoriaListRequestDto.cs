using System;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Auditoria.Dto;

public sealed class AuditoriaListRequestDto : ListRequestDto
{
    public Guid? OrganizacionId
    {
        get; set;
    }
    public string? Accion
    {
        get; set;
    }
    public string? Entidad
    {
        get; set;
    }
    public Guid? ActorId
    {
        get; set;
    }
    public string? ActorNombre
    {
        get; set;
    }
    public DateTimeOffset? DesdeUtc
    {
        get; set;
    }
    public DateTimeOffset? HastaUtc
    {
        get; set;
    }
}
