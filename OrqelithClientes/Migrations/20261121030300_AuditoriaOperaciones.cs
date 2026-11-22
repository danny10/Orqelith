using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithClientes.Core;
#nullable disable
namespace OrqelithClientes.Migrations;
[DbContext(typeof(ClientesDbContext))]
[Migration("20261121030300_AuditoriaOperaciones")]
public sealed class AuditoriaOperaciones : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.CreateTable(
        name: "AuditoriaOperaciones", columns: t => new
        {
            AUDITORIA_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ORGANIZACION_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ACTOR_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: true),
            OPERACION = t.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            TIPO_REGISTRO = t.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
            REGISTRO_ID = t.Column<Guid>(type: "uniqueidentifier", nullable: false),
            FECHA_UTC = t.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: t => t.PrimaryKey("PK_AuditoriaOperaciones", x => x.AUDITORIA_ID));
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("AuditoriaOperaciones");
}
