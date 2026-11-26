using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrqelithAuth.Migrations
{
    /// <inheritdoc />
    public partial class NormalizarColumnasAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RefreshToken_Usuario_UsuarioId",
                table: "RefreshToken");

            migrationBuilder.DropForeignKey(
                name: "FK_RolClaim_Rol_RoleId",
                table: "RolClaim");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioClaim_Usuario_UserId",
                table: "UsuarioClaim");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioLogin_Usuario_UserId",
                table: "UsuarioLogin");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioRol_Rol_RoleId",
                table: "UsuarioRol");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioRol_Usuario_UserId",
                table: "UsuarioRol");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioToken_Usuario_UserId",
                table: "UsuarioToken");

            migrationBuilder.DropIndex(
                name: "UserNameIndex",
                table: "Usuario");

            migrationBuilder.DropIndex(
                name: "RoleNameIndex",
                table: "Rol");

            migrationBuilder.RenameColumn(
                name: "Value",
                table: "UsuarioToken",
                newName: "VALUE");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "UsuarioToken",
                newName: "NAME");

            migrationBuilder.RenameColumn(
                name: "LoginProvider",
                table: "UsuarioToken",
                newName: "LOGIN_PROVIDER");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "UsuarioToken",
                newName: "USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "RoleId",
                table: "UsuarioRol",
                newName: "ROL_ID");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "UsuarioRol",
                newName: "USUARIO_ID");

            migrationBuilder.RenameIndex(
                name: "IX_UsuarioRol_RoleId",
                table: "UsuarioRol",
                newName: "IX_UsuarioRol_ROL_ID");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "UsuarioLogin",
                newName: "USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "ProviderDisplayName",
                table: "UsuarioLogin",
                newName: "PROVIDER_DISPLAY_NAME");

            migrationBuilder.RenameColumn(
                name: "ProviderKey",
                table: "UsuarioLogin",
                newName: "PROVIDER_KEY");

            migrationBuilder.RenameColumn(
                name: "LoginProvider",
                table: "UsuarioLogin",
                newName: "LOGIN_PROVIDER");

            migrationBuilder.RenameIndex(
                name: "IX_UsuarioLogin_UserId",
                table: "UsuarioLogin",
                newName: "IX_UsuarioLogin_USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "UsuarioClaim",
                newName: "USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "ClaimValue",
                table: "UsuarioClaim",
                newName: "CLAIM_VALUE");

            migrationBuilder.RenameColumn(
                name: "ClaimType",
                table: "UsuarioClaim",
                newName: "CLAIM_TYPE");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "UsuarioClaim",
                newName: "USUARIO_CLAIM_ID");

            migrationBuilder.RenameIndex(
                name: "IX_UsuarioClaim_UserId",
                table: "UsuarioClaim",
                newName: "IX_UsuarioClaim_USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "Email",
                table: "Usuario",
                newName: "EMAIL");

            migrationBuilder.RenameColumn(
                name: "Activo",
                table: "Usuario",
                newName: "ACTIVO");

            migrationBuilder.RenameColumn(
                name: "UserName",
                table: "Usuario",
                newName: "USER_NAME");

            migrationBuilder.RenameColumn(
                name: "TwoFactorEnabled",
                table: "Usuario",
                newName: "TWO_FACTOR_ENABLED");

            migrationBuilder.RenameColumn(
                name: "SecurityStamp",
                table: "Usuario",
                newName: "SECURITY_STAMP");

            migrationBuilder.RenameColumn(
                name: "PhoneNumberConfirmed",
                table: "Usuario",
                newName: "PHONE_NUMBER_CONFIRMED");

            migrationBuilder.RenameColumn(
                name: "PhoneNumber",
                table: "Usuario",
                newName: "PHONE_NUMBER");

            migrationBuilder.RenameColumn(
                name: "PasswordHash",
                table: "Usuario",
                newName: "PASSWORD_HASH");

            migrationBuilder.RenameColumn(
                name: "NormalizedUserName",
                table: "Usuario",
                newName: "NORMALIZED_USER_NAME");

            migrationBuilder.RenameColumn(
                name: "NormalizedEmail",
                table: "Usuario",
                newName: "NORMALIZED_EMAIL");

            migrationBuilder.RenameColumn(
                name: "NombreCompleto",
                table: "Usuario",
                newName: "NOMBRE_COMPLETO");

            migrationBuilder.RenameColumn(
                name: "LockoutEnd",
                table: "Usuario",
                newName: "LOCKOUT_END");

            migrationBuilder.RenameColumn(
                name: "LockoutEnabled",
                table: "Usuario",
                newName: "LOCKOUT_ENABLED");

            migrationBuilder.RenameColumn(
                name: "FechaCreacionUtc",
                table: "Usuario",
                newName: "FECHA_CREACION_UTC");

            migrationBuilder.RenameColumn(
                name: "EmailConfirmed",
                table: "Usuario",
                newName: "EMAIL_CONFIRMED");

            migrationBuilder.RenameColumn(
                name: "ConcurrencyStamp",
                table: "Usuario",
                newName: "CONCURRENCY_STAMP");

            migrationBuilder.RenameColumn(
                name: "AccessFailedCount",
                table: "Usuario",
                newName: "ACCESS_FAILED_COUNT");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Usuario",
                newName: "USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "RoleId",
                table: "RolClaim",
                newName: "ROL_ID");

            migrationBuilder.RenameColumn(
                name: "ClaimValue",
                table: "RolClaim",
                newName: "CLAIM_VALUE");

            migrationBuilder.RenameColumn(
                name: "ClaimType",
                table: "RolClaim",
                newName: "CLAIM_TYPE");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "RolClaim",
                newName: "ROL_CLAIM_ID");

            migrationBuilder.RenameIndex(
                name: "IX_RolClaim_RoleId",
                table: "RolClaim",
                newName: "IX_RolClaim_ROL_ID");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Rol",
                newName: "NAME");

            migrationBuilder.RenameColumn(
                name: "NormalizedName",
                table: "Rol",
                newName: "NORMALIZED_NAME");

            migrationBuilder.RenameColumn(
                name: "ConcurrencyStamp",
                table: "Rol",
                newName: "CONCURRENCY_STAMP");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Rol",
                newName: "ROL_ID");

            migrationBuilder.RenameColumn(
                name: "UsuarioId",
                table: "RefreshToken",
                newName: "USUARIO_ID");

            migrationBuilder.RenameColumn(
                name: "TokenHash",
                table: "RefreshToken",
                newName: "TOKEN_HASH");

            migrationBuilder.RenameColumn(
                name: "RevocadoUtc",
                table: "RefreshToken",
                newName: "REVOCADO_UTC");

            migrationBuilder.RenameColumn(
                name: "FechaCreacionUtc",
                table: "RefreshToken",
                newName: "FECHA_CREACION_UTC");

            migrationBuilder.RenameColumn(
                name: "ExpiraUtc",
                table: "RefreshToken",
                newName: "EXPIRA_UTC");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "RefreshToken",
                newName: "REFRESH_TOKEN_ID");

            migrationBuilder.RenameIndex(
                name: "IX_RefreshToken_UsuarioId",
                table: "RefreshToken",
                newName: "IX_RefreshToken_USUARIO_ID");

            migrationBuilder.RenameIndex(
                name: "IX_RefreshToken_TokenHash",
                table: "RefreshToken",
                newName: "IX_RefreshToken_TOKEN_HASH");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "Usuario",
                column: "NORMALIZED_USER_NAME",
                unique: true,
                filter: "[NORMALIZED_USER_NAME] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "Rol",
                column: "NORMALIZED_NAME",
                unique: true,
                filter: "[NORMALIZED_NAME] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_RefreshToken_Usuario_USUARIO_ID",
                table: "RefreshToken",
                column: "USUARIO_ID",
                principalTable: "Usuario",
                principalColumn: "USUARIO_ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RolClaim_Rol_ROL_ID",
                table: "RolClaim",
                column: "ROL_ID",
                principalTable: "Rol",
                principalColumn: "ROL_ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioClaim_Usuario_USUARIO_ID",
                table: "UsuarioClaim",
                column: "USUARIO_ID",
                principalTable: "Usuario",
                principalColumn: "USUARIO_ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioLogin_Usuario_USUARIO_ID",
                table: "UsuarioLogin",
                column: "USUARIO_ID",
                principalTable: "Usuario",
                principalColumn: "USUARIO_ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioRol_Rol_ROL_ID",
                table: "UsuarioRol",
                column: "ROL_ID",
                principalTable: "Rol",
                principalColumn: "ROL_ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioRol_Usuario_USUARIO_ID",
                table: "UsuarioRol",
                column: "USUARIO_ID",
                principalTable: "Usuario",
                principalColumn: "USUARIO_ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioToken_Usuario_USUARIO_ID",
                table: "UsuarioToken",
                column: "USUARIO_ID",
                principalTable: "Usuario",
                principalColumn: "USUARIO_ID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RefreshToken_Usuario_USUARIO_ID",
                table: "RefreshToken");

            migrationBuilder.DropForeignKey(
                name: "FK_RolClaim_Rol_ROL_ID",
                table: "RolClaim");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioClaim_Usuario_USUARIO_ID",
                table: "UsuarioClaim");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioLogin_Usuario_USUARIO_ID",
                table: "UsuarioLogin");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioRol_Rol_ROL_ID",
                table: "UsuarioRol");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioRol_Usuario_USUARIO_ID",
                table: "UsuarioRol");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioToken_Usuario_USUARIO_ID",
                table: "UsuarioToken");

            migrationBuilder.DropIndex(
                name: "UserNameIndex",
                table: "Usuario");

            migrationBuilder.DropIndex(
                name: "RoleNameIndex",
                table: "Rol");

            migrationBuilder.RenameColumn(
                name: "VALUE",
                table: "UsuarioToken",
                newName: "Value");

            migrationBuilder.RenameColumn(
                name: "NAME",
                table: "UsuarioToken",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "LOGIN_PROVIDER",
                table: "UsuarioToken",
                newName: "LoginProvider");

            migrationBuilder.RenameColumn(
                name: "USUARIO_ID",
                table: "UsuarioToken",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "ROL_ID",
                table: "UsuarioRol",
                newName: "RoleId");

            migrationBuilder.RenameColumn(
                name: "USUARIO_ID",
                table: "UsuarioRol",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_UsuarioRol_ROL_ID",
                table: "UsuarioRol",
                newName: "IX_UsuarioRol_RoleId");

            migrationBuilder.RenameColumn(
                name: "USUARIO_ID",
                table: "UsuarioLogin",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "PROVIDER_DISPLAY_NAME",
                table: "UsuarioLogin",
                newName: "ProviderDisplayName");

            migrationBuilder.RenameColumn(
                name: "PROVIDER_KEY",
                table: "UsuarioLogin",
                newName: "ProviderKey");

            migrationBuilder.RenameColumn(
                name: "LOGIN_PROVIDER",
                table: "UsuarioLogin",
                newName: "LoginProvider");

            migrationBuilder.RenameIndex(
                name: "IX_UsuarioLogin_USUARIO_ID",
                table: "UsuarioLogin",
                newName: "IX_UsuarioLogin_UserId");

            migrationBuilder.RenameColumn(
                name: "USUARIO_ID",
                table: "UsuarioClaim",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "CLAIM_VALUE",
                table: "UsuarioClaim",
                newName: "ClaimValue");

            migrationBuilder.RenameColumn(
                name: "CLAIM_TYPE",
                table: "UsuarioClaim",
                newName: "ClaimType");

            migrationBuilder.RenameColumn(
                name: "USUARIO_CLAIM_ID",
                table: "UsuarioClaim",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_UsuarioClaim_USUARIO_ID",
                table: "UsuarioClaim",
                newName: "IX_UsuarioClaim_UserId");

            migrationBuilder.RenameColumn(
                name: "EMAIL",
                table: "Usuario",
                newName: "Email");

            migrationBuilder.RenameColumn(
                name: "ACTIVO",
                table: "Usuario",
                newName: "Activo");

            migrationBuilder.RenameColumn(
                name: "USER_NAME",
                table: "Usuario",
                newName: "UserName");

            migrationBuilder.RenameColumn(
                name: "TWO_FACTOR_ENABLED",
                table: "Usuario",
                newName: "TwoFactorEnabled");

            migrationBuilder.RenameColumn(
                name: "SECURITY_STAMP",
                table: "Usuario",
                newName: "SecurityStamp");

            migrationBuilder.RenameColumn(
                name: "PHONE_NUMBER_CONFIRMED",
                table: "Usuario",
                newName: "PhoneNumberConfirmed");

            migrationBuilder.RenameColumn(
                name: "PHONE_NUMBER",
                table: "Usuario",
                newName: "PhoneNumber");

            migrationBuilder.RenameColumn(
                name: "PASSWORD_HASH",
                table: "Usuario",
                newName: "PasswordHash");

            migrationBuilder.RenameColumn(
                name: "NORMALIZED_USER_NAME",
                table: "Usuario",
                newName: "NormalizedUserName");

            migrationBuilder.RenameColumn(
                name: "NORMALIZED_EMAIL",
                table: "Usuario",
                newName: "NormalizedEmail");

            migrationBuilder.RenameColumn(
                name: "NOMBRE_COMPLETO",
                table: "Usuario",
                newName: "NombreCompleto");

            migrationBuilder.RenameColumn(
                name: "LOCKOUT_END",
                table: "Usuario",
                newName: "LockoutEnd");

            migrationBuilder.RenameColumn(
                name: "LOCKOUT_ENABLED",
                table: "Usuario",
                newName: "LockoutEnabled");

            migrationBuilder.RenameColumn(
                name: "FECHA_CREACION_UTC",
                table: "Usuario",
                newName: "FechaCreacionUtc");

            migrationBuilder.RenameColumn(
                name: "EMAIL_CONFIRMED",
                table: "Usuario",
                newName: "EmailConfirmed");

            migrationBuilder.RenameColumn(
                name: "CONCURRENCY_STAMP",
                table: "Usuario",
                newName: "ConcurrencyStamp");

            migrationBuilder.RenameColumn(
                name: "ACCESS_FAILED_COUNT",
                table: "Usuario",
                newName: "AccessFailedCount");

            migrationBuilder.RenameColumn(
                name: "USUARIO_ID",
                table: "Usuario",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "ROL_ID",
                table: "RolClaim",
                newName: "RoleId");

            migrationBuilder.RenameColumn(
                name: "CLAIM_VALUE",
                table: "RolClaim",
                newName: "ClaimValue");

            migrationBuilder.RenameColumn(
                name: "CLAIM_TYPE",
                table: "RolClaim",
                newName: "ClaimType");

            migrationBuilder.RenameColumn(
                name: "ROL_CLAIM_ID",
                table: "RolClaim",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_RolClaim_ROL_ID",
                table: "RolClaim",
                newName: "IX_RolClaim_RoleId");

            migrationBuilder.RenameColumn(
                name: "NAME",
                table: "Rol",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "NORMALIZED_NAME",
                table: "Rol",
                newName: "NormalizedName");

            migrationBuilder.RenameColumn(
                name: "CONCURRENCY_STAMP",
                table: "Rol",
                newName: "ConcurrencyStamp");

            migrationBuilder.RenameColumn(
                name: "ROL_ID",
                table: "Rol",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "USUARIO_ID",
                table: "RefreshToken",
                newName: "UsuarioId");

            migrationBuilder.RenameColumn(
                name: "TOKEN_HASH",
                table: "RefreshToken",
                newName: "TokenHash");

            migrationBuilder.RenameColumn(
                name: "REVOCADO_UTC",
                table: "RefreshToken",
                newName: "RevocadoUtc");

            migrationBuilder.RenameColumn(
                name: "FECHA_CREACION_UTC",
                table: "RefreshToken",
                newName: "FechaCreacionUtc");

            migrationBuilder.RenameColumn(
                name: "EXPIRA_UTC",
                table: "RefreshToken",
                newName: "ExpiraUtc");

            migrationBuilder.RenameColumn(
                name: "REFRESH_TOKEN_ID",
                table: "RefreshToken",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_RefreshToken_USUARIO_ID",
                table: "RefreshToken",
                newName: "IX_RefreshToken_UsuarioId");

            migrationBuilder.RenameIndex(
                name: "IX_RefreshToken_TOKEN_HASH",
                table: "RefreshToken",
                newName: "IX_RefreshToken_TokenHash");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "Usuario",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "Rol",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_RefreshToken_Usuario_UsuarioId",
                table: "RefreshToken",
                column: "UsuarioId",
                principalTable: "Usuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RolClaim_Rol_RoleId",
                table: "RolClaim",
                column: "RoleId",
                principalTable: "Rol",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioClaim_Usuario_UserId",
                table: "UsuarioClaim",
                column: "UserId",
                principalTable: "Usuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioLogin_Usuario_UserId",
                table: "UsuarioLogin",
                column: "UserId",
                principalTable: "Usuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioRol_Rol_RoleId",
                table: "UsuarioRol",
                column: "RoleId",
                principalTable: "Rol",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioRol_Usuario_UserId",
                table: "UsuarioRol",
                column: "UserId",
                principalTable: "Usuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioToken_Usuario_UserId",
                table: "UsuarioToken",
                column: "UserId",
                principalTable: "Usuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
