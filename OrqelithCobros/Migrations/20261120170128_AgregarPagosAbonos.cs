using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrqelithCobros.Migrations
{
    /// <inheritdoc />
    public partial class AgregarPagosAbonos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Pago",
                columns: table => new
                {
                    PAGO_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    COBRO_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    USUARIO_ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CLAVE_IDEMPOTENCIA = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    REQUEST_HASH = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TIPO_MOVIMIENTO = table.Column<int>(type: "int", nullable: false),
                    MONTO = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SALDO_ANTERIOR = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SALDO_POSTERIOR = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    METODO_PAGO = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    REFERENCIA = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    OBSERVACION = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FECHA_CREACION_UTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pago", x => x.PAGO_ID);
                    table.ForeignKey(
                        name: "FK_Pago_Cobro_COBRO_ID",
                        column: x => x.COBRO_ID,
                        principalTable: "Cobro",
                        principalColumn: "COBRO_ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pago_COBRO_ID_FECHA_CREACION_UTC",
                table: "Pago",
                columns: new[] { "COBRO_ID", "FECHA_CREACION_UTC" });

            migrationBuilder.CreateIndex(
                name: "IX_Pago_USUARIO_ID_CLAVE_IDEMPOTENCIA",
                table: "Pago",
                columns: new[] { "USUARIO_ID", "CLAVE_IDEMPOTENCIA" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pago");
        }
    }
}
