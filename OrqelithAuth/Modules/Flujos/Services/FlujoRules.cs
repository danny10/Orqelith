using OrqelithAuth.Modules.Flujos.Entities;
using System;
using System.Linq;
using BusinessRoles = OrqelithCommon.Constants.Roles;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Flujos.Services;

public static class FlujoRules
{
    public static bool PuedeResolver(string role, string? permissions) => role == BusinessRoles.AdministradorEmpresa ||
        (role == BusinessRoles.Operador && (permissions ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Contains(Permissions.FlujosResolver, StringComparer.Ordinal));

    public static void VerificarResponsables(Guid primero, Guid? segundo, Guid? solicitante = null)
    {
        if (primero == Guid.Empty || segundo == Guid.Empty || segundo == primero ||
            (solicitante.HasValue && (primero == solicitante || segundo == solicitante)))
            throw new ConflictException("Los responsables deben ser distintos entre sí y del solicitante.");
    }

    public static void VerificarDecision(string estado, Guid solicitante, Guid responsable, Guid actor)
    {
        if (estado != FlujoStatus.Pending)
            throw new ConflictException("La solicitud ya está cerrada.");
        if (actor == solicitante || actor != responsable)
            throw new ForbiddenAppException("Solo el responsable asignado, distinto del solicitante, puede decidir.");
    }
}
