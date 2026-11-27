# Troubleshooting

> **Current update:** [Organization administration](ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.

[Español](TROUBLESHOOTING.es.md) · [Index](INDEX.md)

| Symptom | Check |
|---|---|
| `/swagger` missing | Ensure `Development` environment and ports `5101/5102/5103`. |
| SQL connection error | Verify local SQL Server service, instance name, Windows authentication and permissions; never target other databases. |
| `Jwt:Key` missing | Run fresh setup or supply the same private key to all three APIs. |
| `401` although Postman contains a token | Token may be expired or revoked; rerun login/context. Stored value does not guarantee a valid session. |
| `403` for administrator | Check role, permissions, `org_id`, and MFA verified at login (absolute session max 8 hours). |
| `404` for another tenant's customer | This may be the **expected** tenant isolation response. |
| `409` for idempotency/overpayment | Often an **expected** negative test; inspect Postman Test Results. |
| Email unavailable | Mailpit/SMTP isn't running/configured; don't invent identity tokens from SQL. |
| 09-07 session DELETE returns `404` | `sesionId` must identify an existing session owned by current account. |
| Reset password revokes token | Sign in again with updated credentials. |
| Docker resource concerns | Docker is optional; SQL Server + `dotnet run` do not require WSL 2. |

Do not use fresh-instance automation against an existing configured project without reviewing target connections and databases.


For DataSource errors, SQL variables and Global bootstrap, follow the manual [SETUP](SETUP.md). Never run fresh setup on existing databases.
