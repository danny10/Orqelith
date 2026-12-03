using System;

namespace OrqelithAuth.Modules.Auditoria.Dto;

public sealed record AuditoriaItemDto(Guid Id, Guid? ActorId, Guid? OrganizacionId, string Accion, string? Referencia,
    DateTimeOffset CreadaUtc, string? Entidad, string? EntidadId, string? ValoresAnteriores, string? ValoresNuevos,
    string? CamposModificados, string? Motivo, string? TransactionId, string? ActorNombre, string? OrganizacionNombre, string? EntidadNombre);
