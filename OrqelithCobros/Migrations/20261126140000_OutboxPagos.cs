using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithCobros.Migrations;

public partial class OutboxPagos : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OutboxEvent",
            columns: table => new
            {
                EVENTO_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ORGANIZACION_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TIPO_EVENTO = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                PAYLOAD_JSON = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OCURRIDO_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                PUBLICADO_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_OutboxEvent", x => x.EVENTO_ID));
        migrationBuilder.CreateIndex(name: "IX_Outbox_PUB_FECHA_ID", table: "OutboxEvent",
            columns: new[] { "PUBLICADO_UTC", "OCURRIDO_UTC", "EVENTO_ID" });
        migrationBuilder.CreateIndex(name: "IX_Outbox_ORG_FECHA_ID", table: "OutboxEvent",
            columns: new[] { "ORGANIZACION_ID", "OCURRIDO_UTC", "EVENTO_ID" });
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "OutboxEvent");
}
