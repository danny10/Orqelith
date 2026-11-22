using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithCobros.Core;
#nullable disable
namespace OrqelithCobros.Migrations;
[DbContext(typeof(CobrosDbContext))]
[Migration("20261121030200_OrganizacionCobros")]
public sealed class OrganizacionCobros : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Cobro", "Pago", "IdempotencyRecord" })
            migrationBuilder.AddColumn<Guid>("ORGANIZACION_ID", table, type: "uniqueidentifier", nullable: true);
        migrationBuilder.DropIndex("IX_Pago_USUARIO_ID_CLAVE_IDEMPOTENCIA", "Pago");
        migrationBuilder.DropIndex("IX_IdempotencyRecord_USUARIO_ID_CLAVE", "IdempotencyRecord");
        migrationBuilder.CreateIndex("IX_Pago_ORG_USUARIO_CLAVE", "Pago",
            new[] { "ORGANIZACION_ID", "USUARIO_ID", "CLAVE_IDEMPOTENCIA" }, unique: true,
            filter: "[ORGANIZACION_ID] IS NOT NULL");
        migrationBuilder.CreateIndex("IX_IdempotencyRecord_ORG_USUARIO_CLAVE", "IdempotencyRecord",
            new[] { "ORGANIZACION_ID", "USUARIO_ID", "CLAVE" }, unique: true,
            filter: "[ORGANIZACION_ID] IS NOT NULL");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_Pago_ORG_USUARIO_CLAVE", "Pago");
        migrationBuilder.DropIndex("IX_IdempotencyRecord_ORG_USUARIO_CLAVE", "IdempotencyRecord");
        foreach (var table in new[] { "Cobro", "Pago", "IdempotencyRecord" })
            migrationBuilder.DropColumn("ORGANIZACION_ID", table);
        migrationBuilder.CreateIndex("IX_Pago_USUARIO_ID_CLAVE_IDEMPOTENCIA", "Pago",
            new[] { "USUARIO_ID", "CLAVE_IDEMPOTENCIA" }, unique: true);
        migrationBuilder.CreateIndex("IX_IdempotencyRecord_USUARIO_ID_CLAVE", "IdempotencyRecord",
            new[] { "USUARIO_ID", "CLAVE" }, unique: true);
    }
}
