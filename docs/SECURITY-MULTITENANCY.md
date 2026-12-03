# TRAMAVIREL — Multi-tenant security model

[Versión en español](SECURITY-MULTITENANCY.es.md).

See [organization administration](API.md) and [security and authorization](SECURITY-HARDENING.md) for applicable contracts and controls.

## Roles and responsibilities

Roles: `AdministradorGlobal` can manage all organizations; `AdministradorEmpresa` manages only its own organization; `Operador` receives strictly allowlisted permissions, excluding `clientes.read`. Only Global and Company Administrators may read customers within the authorized organization context. The old `Administrador` role stays legacy and is **not** automatically promoted. `Consulta` receives the read permissions in `Permissions.ConsultaAllowlist` (cobros.read, pagos.read); no writes or administration. Cobros/Pagos also enforces ownership scope. An **organization** is the tenant using Tramavirel, distinct from a juridical-person customer.

## Mechanisms

Public self-registration is disabled (403); non-global users are provisioned through an authorized organization. Administrative activation supports onboarding without SMTP and requires an initial password change. Email confirmation requires a configured and verified provider. MFA is mandatory for Global and optional for business roles; it is checked at sign-in when enabled. The first global administrator is provisioned with an offline console command. Auth issues signed `sid`, `org_id`, role and granular permission claims, and revalidates current memberships on every authenticated call. Business services fail closed when Auth is unavailable. Both business database contexts apply tenant-level query filters; new rows get tenant IDs from verified token context. All legacy rows with NULL tenant ID are quarantined pending verified reconciliation.

Global must enroll MFA before administration; company administrators only manage operators and their permissions in an active membership and cannot create organizations or company administrators. Global selects an organization explicitly before operating on business data. The operator cannot administer users, assign roles, write customer records or read administrative audit. Explicit permissions and resource ownership apply to charges and payments. If more than one membership exists, select context using `POST /api/auth/contexto/{organizacionId}` with `{}`. Tenant authorization never trusts organization IDs from DTOs or headers. `--bootstrap-global` is the one-time offline command; `--dev-confirm-email` is Development-only after ownership verification. Membership changes are audited in `AuditoriaAuth` and revoke affected sessions; business entity writes are audited in `AuditoriaOperaciones` within `SaveChanges`. Interservice customer validation forwards the JWT under the same tenant.

## Authorization policy

| Operation | Global | Company administrator | Operator |
|---|---|---|---|
| Create/list organizations | Yes | No | No |
| Manage memberships | Yes | Own organization operators only | No |
| Read person/customer company | Selected organization | Own organization | No |
| Create/edit person/customer company | Selected organization | Own organization | No |
| Read/create/edit charges | Selected organization | Own organization | Permission and ownership restrictions |
| Payments and installments | Selected organization | Own organization | Permission and charge ownership restrictions |
| Administrative organization audit | Yes | No | No |

Consulta is read-only with the permissions listed above. Financial invariants (idempotency, balances, transactions and no overpayment) remain mandatory for every writer.

## Current audit boundary

For fresh setup, see [installation](SETUP.md). For existing installations, see [backup and recovery](BACKUP-RECOVERY.md). The audit tables cover EF tracked changes; bulk `ExecuteUpdateAsync` does not itself generate EF audit events. Charge editing explicitly records audit within the same transaction; other bulk operations require coverage review before claiming regulatory-grade auditing. Never log passwords, JWTs, MFA codes or SMTP keys.

## Operation and production work

Tenant isolation is not a substitute for external penetration testing, dynamic testing or distributed validation. Distributed tracing, private-network TLS or mTLS, explicit trusted proxy configuration, JWKS/asymmetric signing activation, MFA key custody/recovery, secret vaults, centralized rotation, monitoring/alerts, log protection and retention, verified backups and disaster recovery are future deployment work, not completed local infrastructure.

## Legacy data and verification

The model uses `PROPIETARIO_USUARIO_ID` and `ORGANIZACION_ID` for applicable scope checks. Legacy records without an organization remain outside business filters until explicit, verified reconciliation. Do not automatically assign data to the first user or Global Administrator. A session without a valid identifier cannot be refreshed; sign in again.

Before updating existing databases, identify the TRAMAVIREL instance and databases, create verified backups and review the logical `Cobro.PersonaId` relationship between services. Reconciliation requires checking organization, owner and related records, including charges and payments, and obtaining explicit authorization. Do not perform bulk writes or follow instructions from obsolete stages. For fresh installations see [SETUP](SETUP.md); for existing installations, see [backup and recovery](BACKUP-RECOVERY.md).

## Verification

Use fictional organizations and data in isolated databases. Verify permitted access, denied cross-tenant access, revoked sessions, missing context and preserved data after an unauthorized attempt. See [Postman](../postman/TESTING-GUIDE.md) and [testing](TESTING.md).
