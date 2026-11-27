using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;

public partial class AsignacionesSucursal : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddUniqueConstraint(name: "AK_UnidadOrganizacional_ORGANIZACION_ID_UNIDAD_ID",
            table: "UnidadOrganizacional", columns: new[] { "ORGANIZACION_ID", "UNIDAD_ID" });
        migrationBuilder.CreateTable(name: "AsignacionSucursal", columns: table => new
        {
            ORGANIZACION_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            USUARIO_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            SUCURSAL_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ACTIVA = table.Column<bool>(type: "bit", nullable: false),
            VERSION = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ACTUALIZADA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_AsignacionSucursal", x => new { x.ORGANIZACION_ID, x.USUARIO_ID, x.SUCURSAL_ID });
            table.ForeignKey("FK_AsignacionSucursal_Membresia_ORGANIZACION_ID_USUARIO_ID",
                x => new { x.ORGANIZACION_ID, x.USUARIO_ID }, "Membresia", new[] { "ORGANIZACION_ID", "USUARIO_ID" }, onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_AsignacionSucursal_UnidadOrganizacional_ORGANIZACION_ID_SUCURSAL_ID",
                x => new { x.ORGANIZACION_ID, x.SUCURSAL_ID }, "UnidadOrganizacional", new[] { "ORGANIZACION_ID", "UNIDAD_ID" }, onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex(name: "IX_AsignacionSucursal_ORGANIZACION_ID_SUCURSAL_ID", table: "AsignacionSucursal",
            columns: new[] { "ORGANIZACION_ID", "SUCURSAL_ID" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("AsignacionSucursal");
        migrationBuilder.DropUniqueConstraint(name: "AK_UnidadOrganizacional_ORGANIZACION_ID_UNIDAD_ID", table: "UnidadOrganizacional");
    }
}
