using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithAuth.Core;

#nullable disable
namespace OrqelithAuth.Migrations;

[DbContext(typeof(AuthDbContext))]
[Migration("20261121010200_SesionesYBloqueoDeCuenta")]
public sealed class SesionesYBloqueoDeCuenta : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "SESION_ID", table: "RefreshToken", type: "uniqueidentifier", nullable: true);
        migrationBuilder.DropIndex(name: "IX_RefreshToken_USUARIO_ID", table: "RefreshToken");
        migrationBuilder.CreateIndex(
            name: "IX_RefreshToken_USUARIO_ID_SESION_ID", table: "RefreshToken",
            columns: new[] { "USUARIO_ID", "SESION_ID" });
        // Activa bloqueo para cuentas heredadas. No cambia ni elimina sus contraseñas.
        migrationBuilder.Sql("UPDATE [Usuario] SET [LOCKOUT_ENABLED] = 1 WHERE [LOCKOUT_ENABLED] = 0;");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_RefreshToken_USUARIO_ID_SESION_ID", table: "RefreshToken");
        migrationBuilder.DropColumn(name: "SESION_ID", table: "RefreshToken");
        migrationBuilder.CreateIndex(name: "IX_RefreshToken_USUARIO_ID", table: "RefreshToken", column: "USUARIO_ID");
        // No se intenta revertir el bloqueo: no se conoce el estado original individual.
    }
}
