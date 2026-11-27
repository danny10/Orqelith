using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Core;

/// <summary>
/// Mapeo imprescindible de ASP.NET Core Identity y roles iniciales de Orqelith.
/// Los campos heredados de Identity se asignan a columnas SQL UPPER_SNAKE_CASE.
/// Conserva los nombres de las tablas y los identificadores fijos de roles.
/// </summary>
internal static class AuthIdentityModel
{
    internal static void Apply(ModelBuilder builder)
    {
        builder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuario");
            // Propiedades heredadas de IdentityUser<Guid>: no admiten [Column] en Usuario.
            entity.Property(x => x.Id).HasColumnName("USUARIO_ID");
            entity.Property(x => x.UserName).HasColumnName("USER_NAME");
            entity.Property(x => x.NormalizedUserName).HasColumnName("NORMALIZED_USER_NAME");
            entity.Property(x => x.Email).HasColumnName("EMAIL");
            entity.Property(x => x.NormalizedEmail).HasColumnName("NORMALIZED_EMAIL");
            entity.Property(x => x.EmailConfirmed).HasColumnName("EMAIL_CONFIRMED");
            entity.Property(x => x.PasswordHash).HasColumnName("PASSWORD_HASH");
            entity.Property(x => x.SecurityStamp).HasColumnName("SECURITY_STAMP");
            entity.Property(x => x.ConcurrencyStamp).HasColumnName("CONCURRENCY_STAMP");
            entity.Property(x => x.PhoneNumber).HasColumnName("PHONE_NUMBER");
            entity.Property(x => x.PhoneNumberConfirmed).HasColumnName("PHONE_NUMBER_CONFIRMED");
            entity.Property(x => x.TwoFactorEnabled).HasColumnName("TWO_FACTOR_ENABLED");
            entity.Property(x => x.LockoutEnd).HasColumnName("LOCKOUT_END");
            entity.Property(x => x.LockoutEnabled).HasColumnName("LOCKOUT_ENABLED");
            entity.Property(x => x.AccessFailedCount).HasColumnName("ACCESS_FAILED_COUNT");
            entity.Property(x => x.NombreCompleto).HasMaxLength(180).IsRequired();
            entity.HasIndex(x => new
            {
                x.PaisDocumento,
                x.TipoDocumento,
                x.NumeroDocumento
            }).IsUnique()
                .HasDatabaseName("IX_Usuario_Documento")
                .HasFilter("[PAIS_DOCUMENTO] IS NOT NULL AND [TIPO_DOCUMENTO] IS NOT NULL AND [NUMERO_DOCUMENTO] IS NOT NULL");
            entity.Property(x => x.Activo).IsRequired();
            entity.Property(x => x.FechaCreacionUtc).IsRequired();
        });
        builder.Entity<IdentityRole<Guid>>(entity =>
        {
            entity.ToTable("Rol");
            entity.Property(x => x.Id).HasColumnName("ROL_ID");
            entity.Property(x => x.Name).HasColumnName("NAME");
            entity.Property(x => x.NormalizedName).HasColumnName("NORMALIZED_NAME");
            entity.Property(x => x.ConcurrencyStamp).HasColumnName("CONCURRENCY_STAMP");
        });
        builder.Entity<IdentityRole<Guid>>().HasData(
            new IdentityRole<Guid>
            {
                Id = Guid.Parse("a1111111-1111-4111-8111-111111111111"),
                Name = OrqelithCommon.Constants.Roles.Administrador,
                NormalizedName = "ADMINISTRADOR",
                ConcurrencyStamp = "role-administrador-v1"
            },
            new IdentityRole<Guid>
            {
                Id = Guid.Parse("a2222222-2222-4222-8222-222222222222"),
                Name = OrqelithCommon.Constants.Roles.Operador,
                NormalizedName = "OPERADOR",
                ConcurrencyStamp = "role-operador-v1"
            },
            new IdentityRole<Guid>
            {
                Id = Guid.Parse("a4444444-4444-4444-8444-444444444444"),
                Name = OrqelithCommon.Constants.Roles.AdministradorGlobal,
                NormalizedName = "ADMINISTRADORGLOBAL",
                ConcurrencyStamp = "role-admin-global-v1"
            },
            new IdentityRole<Guid>
            {
                Id = Guid.Parse("a5555555-5555-4555-8555-555555555555"),
                Name = OrqelithCommon.Constants.Roles.AdministradorEmpresa,
                NormalizedName = "ADMINISTRADOREMPRESA",
                ConcurrencyStamp = "role-admin-empresa-v1"
            },
            new IdentityRole<Guid>
            {
                Id = Guid.Parse("a3333333-3333-4333-8333-333333333333"),
                Name = OrqelithCommon.Constants.Roles.Consulta,
                NormalizedName = "CONSULTA",
                ConcurrencyStamp = "role-consulta-v1"
            });
        builder.Entity<IdentityUserRole<Guid>>(entity =>
        {
            entity.ToTable("UsuarioRol");
            entity.Property(x => x.UserId).HasColumnName("USUARIO_ID");
            entity.Property(x => x.RoleId).HasColumnName("ROL_ID");
        });
        builder.Entity<IdentityUserClaim<Guid>>(entity =>
        {
            entity.ToTable("UsuarioClaim");
            entity.Property(x => x.Id).HasColumnName("USUARIO_CLAIM_ID");
            entity.Property(x => x.UserId).HasColumnName("USUARIO_ID");
            entity.Property(x => x.ClaimType).HasColumnName("CLAIM_TYPE");
            entity.Property(x => x.ClaimValue).HasColumnName("CLAIM_VALUE");
        });
        builder.Entity<IdentityUserLogin<Guid>>(entity =>
        {
            entity.ToTable("UsuarioLogin");
            entity.Property(x => x.LoginProvider).HasColumnName("LOGIN_PROVIDER");
            entity.Property(x => x.ProviderKey).HasColumnName("PROVIDER_KEY");
            entity.Property(x => x.ProviderDisplayName).HasColumnName("PROVIDER_DISPLAY_NAME");
            entity.Property(x => x.UserId).HasColumnName("USUARIO_ID");
        });
        builder.Entity<IdentityUserToken<Guid>>(entity =>
        {
            entity.ToTable("UsuarioToken");
            entity.Property(x => x.UserId).HasColumnName("USUARIO_ID");
            entity.Property(x => x.LoginProvider).HasColumnName("LOGIN_PROVIDER");
            entity.Property(x => x.Name).HasColumnName("NAME");
            entity.Property(x => x.Value).HasColumnName("VALUE");
        });
        builder.Entity<IdentityRoleClaim<Guid>>(entity =>
        {
            entity.ToTable("RolClaim");
            entity.Property(x => x.Id).HasColumnName("ROL_CLAIM_ID");
            entity.Property(x => x.RoleId).HasColumnName("ROL_ID");
            entity.Property(x => x.ClaimType).HasColumnName("CLAIM_TYPE");
            entity.Property(x => x.ClaimValue).HasColumnName("CLAIM_VALUE");
        });
        builder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshToken");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new
            {
                x.UsuarioId,
                x.SesionId
            });
            entity.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
