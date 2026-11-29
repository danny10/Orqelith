using System;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithCobros.Modules.Cobros.Mapper;

public static class CobroMapper
{
    public static Cobro ToEntity(CreateCobroDto dto, PersonaSummaryDto persona, Guid usuarioId) => new()
    {
        PersonaId = persona.Id,
        UsuarioId = usuarioId,
        NombreCliente = persona.NombreDisplay,
        TipoCobro = dto.TipoCobro,
        Descripcion = dto.Descripcion.Trim(),
        ValorTotal = dto.ValorTotal,
        SaldoPendiente = dto.ValorTotal,
        Moneda = dto.Moneda.Trim().ToUpperInvariant(),
        FechaVencimiento = dto.FechaVencimiento,
        Estado = EstadoCobro.Pendiente
    };

    public static CobroResponseDto ToResponse(Cobro c) => new(c.Id, c.PersonaId, c.UsuarioId,
        c.NombreCliente, c.TipoCobro, c.Descripcion, c.ValorTotal, c.SaldoPendiente,
        c.Moneda, c.Estado, c.FechaVencimiento, c.FechaCreacionUtc, c.RowVersion);
}
