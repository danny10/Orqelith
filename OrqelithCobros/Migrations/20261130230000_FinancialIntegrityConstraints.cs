using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithCobros.Migrations;

public partial class FinancialIntegrityConstraints : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // SQL Server validates existing rows. Do not repair or bypass inconsistent history.
        migrationBuilder.AddCheckConstraint(name: "CK_Cobro_IMPORTES", table: "Cobro",
            sql: "[VALOR_TOTAL] > 0 AND [SALDO_PENDIENTE] >= 0 AND [SALDO_PENDIENTE] <= [VALOR_TOTAL]");
        migrationBuilder.AddCheckConstraint(name: "CK_Cobro_MONEDA", table: "Cobro",
            sql: "LEN([MONEDA]) = 3");
        migrationBuilder.AddCheckConstraint(name: "CK_Pago_IMPORTES", table: "Pago",
            sql: "[MONTO] > 0 AND [SALDO_ANTERIOR] > 0 AND [SALDO_POSTERIOR] >= 0 AND [SALDO_POSTERIOR] = [SALDO_ANTERIOR] - [MONTO]");
        migrationBuilder.AddCheckConstraint(name: "CK_Pago_TIPO_MOVIMIENTO", table: "Pago",
            sql: "([TIPO_MOVIMIENTO] = 1 AND [SALDO_POSTERIOR] > 0) OR ([TIPO_MOVIMIENTO] = 2 AND [SALDO_POSTERIOR] = 0)");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(name: "CK_Pago_TIPO_MOVIMIENTO", table: "Pago");
        migrationBuilder.DropCheckConstraint(name: "CK_Pago_IMPORTES", table: "Pago");
        migrationBuilder.DropCheckConstraint(name: "CK_Cobro_MONEDA", table: "Cobro");
        migrationBuilder.DropCheckConstraint(name: "CK_Cobro_IMPORTES", table: "Cobro");
    }
}
