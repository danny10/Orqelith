using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithAuth.Core;
#nullable disable
namespace OrqelithAuth.Migrations;
[DbContext(typeof(AuthDbContext))]
[Migration("20261122010000_IndicesListadosYAuditoria")]
public sealed class IndicesListadosYAuditoria : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_AuditoriaAuth_ORG_FECHA_ID", table: "AuditoriaAuth", columns: new[] { "ORGANIZACION_ID", "CREADA_UTC", "AUDITORIA_ID" });
        migrationBuilder.CreateIndex(
            name: "IX_Organizacion_NOMBRE_ID", table: "Organizacion", columns: new[] { "NOMBRE", "ORGANIZACION_ID" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Organizacion_NOMBRE_ID", table: "Organizacion");
        migrationBuilder.DropIndex(name: "IX_AuditoriaAuth_ORG_FECHA_ID", table: "AuditoriaAuth");
    }
}
