using System;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Auth.Dto;

public sealed class SesionesListRequestDto : ListRequestDto
{
    public Guid? SesionId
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
