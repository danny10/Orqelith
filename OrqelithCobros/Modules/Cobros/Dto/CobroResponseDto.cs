using System;
using OrqelithCommon.Dto;
using OrqelithCobros.Modules.Cobros.Entities;

namespace OrqelithCobros.Modules.Cobros.Dto;

public sealed record CobroResponseDto(Guid Id, Guid PersonaId, Guid UsuarioId, string NombreCliente,
    TipoCobro TipoCobro, string Descripcion, decimal ValorTotal, decimal SaldoPendiente,
    string Moneda, EstadoCobro Estado, DateOnly FechaVencimiento, DateTimeOffset FechaCreacionUtc, byte[] RowVersion) : IResourceResponse;
