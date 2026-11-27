using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;

public partial class ConfiguracionModular : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OrganizacionModulo",
            columns: table => new
            {
                ORGANIZACION_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                MODULO_CODIGO = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ADMITE_ALTAS = table.Column<bool>(type: "bit", nullable: false),
                VERSION = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ACTUALIZADA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OrganizacionModulo", x => new { x.ORGANIZACION_ID, x.MODULO_CODIGO });
                table.ForeignKey("FK_OrganizacionModulo_Organizacion_ORGANIZACION_ID", x => x.ORGANIZACION_ID,
                    "Organizacion", "ORGANIZACION_ID", onDelete: ReferentialAction.Restrict);
            });
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("OrganizacionModulo");
}
