using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;

public partial class EstructuraEmpresarial : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UnidadOrganizacional",
            columns: table => new
            {
                UNIDAD_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ORGANIZACION_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TIPO = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                CODIGO = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                NOMBRE = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                ACTIVA = table.Column<bool>(type: "bit", nullable: false),
                VERSION = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CREADA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ACTUALIZADA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UnidadOrganizacional", x => x.UNIDAD_ID);
                table.ForeignKey("FK_UnidadOrganizacional_Organizacion_ORGANIZACION_ID", x => x.ORGANIZACION_ID,
                    "Organizacion", "ORGANIZACION_ID", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex(name: "IX_UnidadOrganizacional_ORGANIZACION_ID_TIPO_CODIGO", table: "UnidadOrganizacional",
            columns: new[] { "ORGANIZACION_ID", "TIPO", "CODIGO" }, unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("UnidadOrganizacional");
}
