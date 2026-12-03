using System;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Contracts;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Modules.Personal.Dto;
using CompanyRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Users.Repository;

public sealed class AccountProvisioningRepository(AuthDbContext db)
{
    internal Task<bool> HasMembershipAsync(Guid id) => db.Membresias.AnyAsync(m => m.UsuarioId == id);
    internal Task<bool> DocumentExistsAsync(DatosPersonalesDto dto, Guid? id, string number, CancellationToken ct) =>
        db.Users.AnyAsync(u => (!id.HasValue || u.Id != id.Value) && u.PaisDocumento == dto.PaisDocumento && u.TipoDocumento == dto.TipoDocumento && u.NumeroDocumento == number, ct);
    internal void AddAudit(AuditEvent audit) => db.EventosAuditoria.Add(audit);
}
