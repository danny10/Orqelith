using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace OrqelithAuth.Migrations;

public partial class AprobacionesDosEtapas : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "SEGUNDO_RESPONSABLE_ID", table: "ReglaFlujo", type: "uniqueidentifier", nullable: true);
        migrationBuilder.CreateIndex("IX_ReglaFlujo_ORGANIZACION_ID_SEGUNDO_RESPONSABLE_ID", "ReglaFlujo", new[] { "ORGANIZACION_ID", "SEGUNDO_RESPONSABLE_ID" });
        migrationBuilder.AddForeignKey(name: "FK_ReglaFlujo_Membresia_ORGANIZACION_ID_SEGUNDO_RESPONSABLE_ID", table: "ReglaFlujo", columns: new[] { "ORGANIZACION_ID", "SEGUNDO_RESPONSABLE_ID" }, principalTable: "Membresia", principalColumns: new[] { "ORGANIZACION_ID", "USUARIO_ID" }, onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddColumn<Guid>(name: "SIGUIENTE_RESPONSABLE_ID", table: "SolicitudFlujo", type: "uniqueidentifier", nullable: true);
        migrationBuilder.CreateIndex("IX_SolicitudFlujo_ORGANIZACION_ID_SIGUIENTE_RESPONSABLE_ID", "SolicitudFlujo", new[] { "ORGANIZACION_ID", "SIGUIENTE_RESPONSABLE_ID" });
        migrationBuilder.AddForeignKey(name: "FK_SolicitudFlujo_Membresia_ORGANIZACION_ID_SIGUIENTE_RESPONSABLE_ID", table: "SolicitudFlujo", columns: new[] { "ORGANIZACION_ID", "SIGUIENTE_RESPONSABLE_ID" }, principalTable: "Membresia", principalColumns: new[] { "ORGANIZACION_ID", "USUARIO_ID" }, onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddColumn<Guid>(name: "PRIMER_APROBADOR_ID", table: "SolicitudFlujo", type: "uniqueidentifier", nullable: true);
        migrationBuilder.CreateIndex("IX_SolicitudFlujo_ORGANIZACION_ID_PRIMER_APROBADOR_ID", "SolicitudFlujo", new[] { "ORGANIZACION_ID", "PRIMER_APROBADOR_ID" });
        migrationBuilder.AddForeignKey(name: "FK_SolicitudFlujo_Membresia_ORGANIZACION_ID_PRIMER_APROBADOR_ID", table: "SolicitudFlujo", columns: new[] { "ORGANIZACION_ID", "PRIMER_APROBADOR_ID" }, principalTable: "Membresia", principalColumns: new[] { "ORGANIZACION_ID", "USUARIO_ID" }, onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddCheckConstraint("CK_ReglaFlujo_ETAPAS", "ReglaFlujo", "[SEGUNDO_RESPONSABLE_ID] IS NULL OR [SEGUNDO_RESPONSABLE_ID] <> [RESPONSABLE_ID]");
        migrationBuilder.AddCheckConstraint("CK_SolicitudFlujo_ETAPAS", "SolicitudFlujo", "([SIGUIENTE_RESPONSABLE_ID] IS NULL OR ([SIGUIENTE_RESPONSABLE_ID] <> [SOLICITANTE_ID] AND [SIGUIENTE_RESPONSABLE_ID] <> [RESPONSABLE_ID] AND [PRIMER_APROBADOR_ID] IS NULL AND [ESTADO] <> 'aprobada')) AND ([PRIMER_APROBADOR_ID] IS NULL OR ([PRIMER_APROBADOR_ID] <> [SOLICITANTE_ID] AND [PRIMER_APROBADOR_ID] <> [RESPONSABLE_ID]))");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [ReglaFlujo] WHERE [SEGUNDO_RESPONSABLE_ID] IS NOT NULL) OR EXISTS (SELECT 1 FROM [SolicitudFlujo] WHERE [SIGUIENTE_RESPONSABLE_ID] IS NOT NULL OR [PRIMER_APROBADOR_ID] IS NOT NULL) THROW 51000, 'No se puede revertir una migracion con aprobaciones de dos etapas.', 1;");
        migrationBuilder.DropCheckConstraint("CK_SolicitudFlujo_ETAPAS", "SolicitudFlujo");
        migrationBuilder.DropCheckConstraint("CK_ReglaFlujo_ETAPAS", "ReglaFlujo");
        migrationBuilder.DropForeignKey("FK_ReglaFlujo_Membresia_ORGANIZACION_ID_SEGUNDO_RESPONSABLE_ID", "ReglaFlujo");
        migrationBuilder.DropIndex("IX_ReglaFlujo_ORGANIZACION_ID_SEGUNDO_RESPONSABLE_ID", "ReglaFlujo");
        migrationBuilder.DropColumn("SEGUNDO_RESPONSABLE_ID", "ReglaFlujo");
        migrationBuilder.DropForeignKey("FK_SolicitudFlujo_Membresia_ORGANIZACION_ID_SIGUIENTE_RESPONSABLE_ID", "SolicitudFlujo");
        migrationBuilder.DropIndex("IX_SolicitudFlujo_ORGANIZACION_ID_SIGUIENTE_RESPONSABLE_ID", "SolicitudFlujo");
        migrationBuilder.DropColumn("SIGUIENTE_RESPONSABLE_ID", "SolicitudFlujo");
        migrationBuilder.DropForeignKey("FK_SolicitudFlujo_Membresia_ORGANIZACION_ID_PRIMER_APROBADOR_ID", "SolicitudFlujo");
        migrationBuilder.DropIndex("IX_SolicitudFlujo_ORGANIZACION_ID_PRIMER_APROBADOR_ID", "SolicitudFlujo");
        migrationBuilder.DropColumn("PRIMER_APROBADOR_ID", "SolicitudFlujo");
    }
}
