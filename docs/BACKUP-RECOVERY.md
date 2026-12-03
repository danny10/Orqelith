# Backup, upgrades and recovery

Before upgrading an existing installation: stop writes, identify instance and SQL databases, backup code and private settings (Development, User Secrets and MFA keys outside the repository), and backup all three SQL databases. Never commit secrets. Restrict access and encrypt/retain backups according to environment requirements. Identify effective database names: fresh installations use `TramavirelAuthDb`, `TramavirelClientesDb` and `TramavirelCobrosDb`; legacy installations may use `OrqelithAuthDb`, `OrqelithClientesDb` and `OrqelithCobrosDb`. Do not rename existing databases. In SSMS for each confirmed database: Tasks > Back Up, Full, Copy-only, new private destination accessible by SQL service account; enable checksum. Confirm success and run RESTORE VERIFYONLY WITH CHECKSUM using the actual backup path. VERIFYONLY is not a tested restoration.

For a restore test use an isolated instance, new database names, Files/Relocate all files to distinct paths, never overwrite original databases. Check capacity, access and destination before running. Verify EF history, counts, login/MFA using corresponding private configuration, data consistency and functional tests. Do not transfer private keys to untrusted computers. If an upgrade fails after writes, consider coordinated restoration of all three databases and compatible code; avoid destructive Down migrations. Isolate traffic during recovery. Record sanitized evidence. Recovery must be demonstrated by an isolated restore test.

Upgrade: `git pull --ff-only` only in a clean checkout, review changes and backups, apply only pending migrations under the [controlled upgrade procedure](BACKUP-RECOVERY.es.md), with explicit authorization, verify health/readiness. A documentation change requires no migration or reinstall. Do not bootstrap or regenerate JWT/MFA on an existing installation. No production restore without approved procedure and maintenance window.

## Controlled upgrade of an existing installation

This procedure applies to existing installations only. For a fresh installation follow [setup](SETUP.md). Do not repeat the fresh installer, recreate databases, regenerate JWT/MFA or bootstrap again.

1. Identify the installed commit and target revision; review schema changes and compatibility across all three services. Documentation updates do not require migrations.
2. Stop applications and writes; verify the actual SQL instance and all three effective databases. Do not infer a database's identity from its name. Back up source, private configuration, MFA key ring and SQL databases; verify backups and plan coordinated recovery.
3. Check EF migration history and pending migrations for each service. Obtain explicit approval for the target databases and pending migrations before applying anything. Do not create new migrations to address installation errors.
4. Restore tools/dependencies and build compatible code. Verify effective `TRAMAVIREL_AUTH_DB_CONNECTION_STRING`, `TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING`, `TRAMAVIREL_COBROS_DB_CONNECTION_STRING`, private configuration and design-time factories. Run `dotnet ef database update` only for the approved project, context and connection, in Auth → Clientes → Cobros order. See [data model](DATA-MODEL.md) and the service migration READMEs.
5. Check EF history and absence of pending migrations. Start with original settings; verify `/health`, `/health/ready`, login, MFA, permissions, isolation and affected operations. Never create a new Global if one exists.
6. On error stop, investigate the first failure and avoid blind writes or destructive Down migrations. Recovery requires compatible code, coordinated databases and keys.

Legacy commercial records without `ORGANIZACION_ID` remain outside normal business access. Reconcile each record and associated charges/payments individually with verified ownership, authorization and backups. Do not bulk assign records by assumption. Run SQL integration tests only against disposable isolated local databases, never working databases. Treat 401, 403 and 404 according to authentication, context and resource isolation; do not remove safeguards to force success.

### Recovery criteria

Back up both Auth Data Protection rings (Identity and MFA/recovery queue), not only the database. For Docker retain `orqelith_auth_keys` and verify permissions before restoration. Windows DPAPI depends on the account/machine; copying XML alone does not guarantee recovery on another PC. When using certificates, securely retain private keys and previous certificates. Agree RPO/RTO before production and measure them in an isolated restore exercise. No guaranteed objectives or enabled CD.

To export reviewable idempotent SQL without running migrations use `scripts/EXPORTAR_MIGRACIONES_SQL.ps1`. Three files and hashes are generated in Downloads; exporting does not authorize applying them.
