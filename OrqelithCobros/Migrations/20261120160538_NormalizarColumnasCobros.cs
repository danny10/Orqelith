using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrqelithCobros.Migrations
{
    /// <inheritdoc />
    public partial class NormalizarColumnasCobros : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IdempotencyRecord_Cobro_CobroId",
                table: "IdempotencyRecord");

            migrationBuilder.RenameColumn(
                name: "Clave",
                table: "IdempotencyRecord",
                newName: "CLAVE");

            migrationBuilder.RenameColumn(
                name: "UsuarioId",
                table: "IdempotencyRecord",
                newName: "USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "RequestHash",
                table: "IdempotencyRecord",
                newName: "REQUEST_HASH");

            migrationBuilder.RenameColumn(
                name: "FechaCreacionUtc",
                table: "IdempotencyRecord",
                newName: "FECHA_CREACION_UTC");

            migrationBuilder.RenameColumn(
                name: "CobroId",
                table: "IdempotencyRecord",
                newName: "COBRO_ID");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "IdempotencyRecord",
                newName: "IDEMPOTENCY_RECORD_ID");

            migrationBuilder.RenameIndex(
                name: "IX_IdempotencyRecord_UsuarioId_Clave",
                table: "IdempotencyRecord",
                newName: "IX_IdempotencyRecord_USUARIO_ID_CLAVE");

            migrationBuilder.RenameIndex(
                name: "IX_IdempotencyRecord_CobroId",
                table: "IdempotencyRecord",
                newName: "IX_IdempotencyRecord_COBRO_ID");

            migrationBuilder.RenameColumn(
                name: "Moneda",
                table: "Cobro",
                newName: "MONEDA");

            migrationBuilder.RenameColumn(
                name: "Estado",
                table: "Cobro",
                newName: "ESTADO");

            migrationBuilder.RenameColumn(
                name: "Descripcion",
                table: "Cobro",
                newName: "DESCRIPCION");

            migrationBuilder.RenameColumn(
                name: "ValorTotal",
                table: "Cobro",
                newName: "VALOR_TOTAL");

            migrationBuilder.RenameColumn(
                name: "UsuarioId",
                table: "Cobro",
                newName: "USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "TipoCobro",
                table: "Cobro",
                newName: "TIPO_COBRO");

            migrationBuilder.RenameColumn(
                name: "SaldoPendiente",
                table: "Cobro",
                newName: "SALDO_PENDIENTE");

            migrationBuilder.RenameColumn(
                name: "PersonaId",
                table: "Cobro",
                newName: "PERSONA_ID");

            migrationBuilder.RenameColumn(
                name: "NombreCliente",
                table: "Cobro",
                newName: "NOMBRE_CLIENTE");

            migrationBuilder.RenameColumn(
                name: "FechaVencimiento",
                table: "Cobro",
                newName: "FECHA_VENCIMIENTO");

            migrationBuilder.RenameColumn(
                name: "FechaCreacionUtc",
                table: "Cobro",
                newName: "FECHA_CREACION_UTC");

            migrationBuilder.RenameColumn(
                name: "FechaActualizacionUtc",
                table: "Cobro",
                newName: "FECHA_ACTUALIZACION_UTC");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Cobro",
                newName: "COBRO_ID");

            migrationBuilder.RenameIndex(
                name: "IX_Cobro_UsuarioId",
                table: "Cobro",
                newName: "IX_Cobro_USUARIO_ID");

            migrationBuilder.RenameIndex(
                name: "IX_Cobro_PersonaId",
                table: "Cobro",
                newName: "IX_Cobro_PERSONA_ID");

            migrationBuilder.AddForeignKey(
                name: "FK_IdempotencyRecord_Cobro_COBRO_ID",
                table: "IdempotencyRecord",
                column: "COBRO_ID",
                principalTable: "Cobro",
                principalColumn: "COBRO_ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IdempotencyRecord_Cobro_COBRO_ID",
                table: "IdempotencyRecord");

            migrationBuilder.RenameColumn(
                name: "CLAVE",
                table: "IdempotencyRecord",
                newName: "Clave");

            migrationBuilder.RenameColumn(
                name: "USUARIO_ID",
                table: "IdempotencyRecord",
                newName: "UsuarioId");

            migrationBuilder.RenameColumn(
                name: "REQUEST_HASH",
                table: "IdempotencyRecord",
                newName: "RequestHash");

            migrationBuilder.RenameColumn(
                name: "FECHA_CREACION_UTC",
                table: "IdempotencyRecord",
                newName: "FechaCreacionUtc");

            migrationBuilder.RenameColumn(
                name: "COBRO_ID",
                table: "IdempotencyRecord",
                newName: "CobroId");

            migrationBuilder.RenameColumn(
                name: "IDEMPOTENCY_RECORD_ID",
                table: "IdempotencyRecord",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_IdempotencyRecord_USUARIO_ID_CLAVE",
                table: "IdempotencyRecord",
                newName: "IX_IdempotencyRecord_UsuarioId_Clave");

            migrationBuilder.RenameIndex(
                name: "IX_IdempotencyRecord_COBRO_ID",
                table: "IdempotencyRecord",
                newName: "IX_IdempotencyRecord_CobroId");

            migrationBuilder.RenameColumn(
                name: "MONEDA",
                table: "Cobro",
                newName: "Moneda");

            migrationBuilder.RenameColumn(
                name: "ESTADO",
                table: "Cobro",
                newName: "Estado");

            migrationBuilder.RenameColumn(
                name: "DESCRIPCION",
                table: "Cobro",
                newName: "Descripcion");

            migrationBuilder.RenameColumn(
                name: "VALOR_TOTAL",
                table: "Cobro",
                newName: "ValorTotal");

            migrationBuilder.RenameColumn(
                name: "USUARIO_ID",
                table: "Cobro",
                newName: "UsuarioId");

            migrationBuilder.RenameColumn(
                name: "TIPO_COBRO",
                table: "Cobro",
                newName: "TipoCobro");

            migrationBuilder.RenameColumn(
                name: "SALDO_PENDIENTE",
                table: "Cobro",
                newName: "SaldoPendiente");

            migrationBuilder.RenameColumn(
                name: "PERSONA_ID",
                table: "Cobro",
                newName: "PersonaId");

            migrationBuilder.RenameColumn(
                name: "NOMBRE_CLIENTE",
                table: "Cobro",
                newName: "NombreCliente");

            migrationBuilder.RenameColumn(
                name: "FECHA_VENCIMIENTO",
                table: "Cobro",
                newName: "FechaVencimiento");

            migrationBuilder.RenameColumn(
                name: "FECHA_CREACION_UTC",
                table: "Cobro",
                newName: "FechaCreacionUtc");

            migrationBuilder.RenameColumn(
                name: "FECHA_ACTUALIZACION_UTC",
                table: "Cobro",
                newName: "FechaActualizacionUtc");

            migrationBuilder.RenameColumn(
                name: "COBRO_ID",
                table: "Cobro",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_Cobro_USUARIO_ID",
                table: "Cobro",
                newName: "IX_Cobro_UsuarioId");

            migrationBuilder.RenameIndex(
                name: "IX_Cobro_PERSONA_ID",
                table: "Cobro",
                newName: "IX_Cobro_PersonaId");

            migrationBuilder.AddForeignKey(
                name: "FK_IdempotencyRecord_Cobro_CobroId",
                table: "IdempotencyRecord",
                column: "CobroId",
                principalTable: "Cobro",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
