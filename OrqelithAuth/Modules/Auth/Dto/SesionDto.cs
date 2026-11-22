using System;

namespace OrqelithAuth.Modules.Auth.Dto;

public sealed record SesionDto(Guid SesionId, DateTimeOffset FechaCreacionUtc, DateTimeOffset ExpiraUtc);
