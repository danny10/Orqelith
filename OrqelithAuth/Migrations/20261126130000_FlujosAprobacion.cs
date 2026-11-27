using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;

public partial class FlujosAprobacion : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "ReglaFlujo", columns: table => new
            {
                ORGANIZACION_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CODIGO = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                NOMBRE = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                RESPONSABLE_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ACTIVA = table.Column<bool>(type: "bit", nullable: false),
                VERSION = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ACTUALIZADA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            }, constraints: table =>
            {
                table.PrimaryKey("PK_ReglaFlujo", x => new { x.ORGANIZACION_ID, x.CODIGO });
                table.ForeignKey("FK_ReglaFlujo_Membresia_ORGANIZACION_ID_RESPONSABLE_ID", x => new { x.ORGANIZACION_ID, x.RESPONSABLE_ID }, "Membresia", new[] { "ORGANIZACION_ID", "USUARIO_ID" }, onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_ReglaFlujo_ORGANIZACION_ID_RESPONSABLE_ID", "ReglaFlujo", new[] { "ORGANIZACION_ID", "RESPONSABLE_ID" });
        migrationBuilder.CreateTable(name: "SolicitudFlujo", columns: table => new
            {
                ORGANIZACION_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SOLICITUD_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                REGLA_CODIGO = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                REGLA_VERSION = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                REGLA_NOMBRE = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                TITULO = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                MOTIVO = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                MOTIVO_RESOLUCION = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                SOLICITANTE_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RESPONSABLE_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ESTADO = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                VERSION = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CREADA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RESUELTA_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                RESUELTA_POR = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            }, constraints: table =>
            {
                table.PrimaryKey("PK_SolicitudFlujo", x => new { x.ORGANIZACION_ID, x.SOLICITUD_ID });
                table.CheckConstraint("CK_SolicitudFlujo_ESTADO", "[ESTADO] IN ('pendiente','aprobada','rechazada','cancelada')");
                table.CheckConstraint("CK_SolicitudFlujo_SEPARACION", "[SOLICITANTE_ID] <> [RESPONSABLE_ID]");
                table.CheckConstraint("CK_SolicitudFlujo_RESOLUCION", "([ESTADO] = 'pendiente' AND [RESUELTA_UTC] IS NULL AND [RESUELTA_POR] IS NULL AND [MOTIVO_RESOLUCION] IS NULL) OR ([ESTADO] <> 'pendiente' AND [RESUELTA_UTC] IS NOT NULL AND [RESUELTA_POR] IS NOT NULL AND [MOTIVO_RESOLUCION] IS NOT NULL AND ([ESTADO] = 'cancelada' OR [RESUELTA_POR] = [RESPONSABLE_ID]))");
                table.ForeignKey("FK_SolicitudFlujo_ReglaFlujo_ORGANIZACION_ID_REGLA_CODIGO", x => new { x.ORGANIZACION_ID, x.REGLA_CODIGO }, "ReglaFlujo", new[] { "ORGANIZACION_ID", "CODIGO" }, onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_SolicitudFlujo_Membresia_ORGANIZACION_ID_RESPONSABLE_ID", x => new { x.ORGANIZACION_ID, x.RESPONSABLE_ID }, "Membresia", new[] { "ORGANIZACION_ID", "USUARIO_ID" }, onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_SolicitudFlujo_Usuario_SOLICITANTE_ID", x => x.SOLICITANTE_ID, "Usuario", "USUARIO_ID", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_SolicitudFlujo_ORGANIZACION_ID_CREADA_UTC_SOLICITUD_ID", "SolicitudFlujo", new[] { "ORGANIZACION_ID", "CREADA_UTC", "SOLICITUD_ID" });
        migrationBuilder.CreateIndex("IX_SolicitudFlujo_ORGANIZACION_ID_SOLICITANTE_ID_CREADA_UTC", "SolicitudFlujo", new[] { "ORGANIZACION_ID", "SOLICITANTE_ID", "CREADA_UTC" });
        migrationBuilder.CreateIndex("IX_SolicitudFlujo_ORGANIZACION_ID_RESPONSABLE_ID_CREADA_UTC", "SolicitudFlujo", new[] { "ORGANIZACION_ID", "RESPONSABLE_ID", "CREADA_UTC" });
        migrationBuilder.CreateIndex("IX_SolicitudFlujo_ORGANIZACION_ID_REGLA_CODIGO", "SolicitudFlujo", new[] { "ORGANIZACION_ID", "REGLA_CODIGO" });
        migrationBuilder.CreateIndex("IX_SolicitudFlujo_SOLICITANTE_ID", "SolicitudFlujo", "SOLICITANTE_ID");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("SolicitudFlujo");
        migrationBuilder.DropTable("ReglaFlujo");
    }
}
