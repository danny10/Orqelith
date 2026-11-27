using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;

public partial class EspacioPersonal : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EspacioPersonal",
            columns: table => new
            {
                ESPACIO_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                USUARIO_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                NOMBRE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                VERSION = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CREADA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ACTUALIZADA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EspacioPersonal", x => x.ESPACIO_ID);
                table.ForeignKey("FK_EspacioPersonal_Usuario_USUARIO_ID", x => x.USUARIO_ID,
                    "Usuario", "USUARIO_ID", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex(name: "UX_EspacioPersonal_USUARIO_ID", table: "EspacioPersonal", column: "USUARIO_ID", unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("EspacioPersonal");
}
