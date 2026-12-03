using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace OrqelithAuth.Migrations;

public partial class DurablePasswordRecovery : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "PasswordRecoveryRequest", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ProtectedEmail = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
            CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ExpiresUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            AvailableUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            AttemptCount = table.Column<int>(type: "int", nullable: false),
            LeaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_PasswordRecoveryRequest", x => x.Id));
        migrationBuilder.CreateIndex(name: "IX_PasswordRecoveryRequest_AvailableUtc_CreatedUtc_Id", table: "PasswordRecoveryRequest",
            columns: new[] { "AvailableUtc", "CreatedUtc", "Id" });
        migrationBuilder.CreateIndex(name: "IX_PasswordRecoveryRequest_ExpiresUtc", table: "PasswordRecoveryRequest", column: "ExpiresUtc");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Explicit downgrade loses pending recovery requests; drain them first and obtain authorization.
        migrationBuilder.DropTable(name: "PasswordRecoveryRequest");
    }
}
