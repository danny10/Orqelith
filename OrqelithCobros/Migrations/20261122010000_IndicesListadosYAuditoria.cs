using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithCobros.Core;
#nullable disable
namespace OrqelithCobros.Migrations;
[DbContext(typeof(CobrosDbContext))]
[Migration("20261122010000_IndicesListadosYAuditoria")]
public sealed class IndicesListadosYAuditoria : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Cobro_ORG_PERSONA_FECHA_ID", table: "Cobro", columns: new[] { "ORGANIZACION_ID", "PERSONA_ID", "FECHA_CREACION_UTC", "COBRO_ID" });
        migrationBuilder.CreateIndex(
            name: "IX_AuditoriaOperaciones_ORG_FECHA_ID", table: "AuditoriaOperaciones", columns: new[] { "ORGANIZACION_ID", "FECHA_UTC", "AUDITORIA_ID" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_AuditoriaOperaciones_ORG_FECHA_ID", table: "AuditoriaOperaciones");
        migrationBuilder.DropIndex(name: "IX_Cobro_ORG_PERSONA_FECHA_ID", table: "Cobro");
    }
}
