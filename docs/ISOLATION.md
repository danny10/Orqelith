> **Transition note (2026-11-21):** this page documents earlier security behavior. The current candidate architecture is in [Security multitenancy](SECURITY-MULTITENANCY.md) and the [safe local migration guide](MIGRACION-LOCAL-SEGURA.es.md). Do not reuse old instructions that conflict with the tenant migration.

# Customer isolation and legacy migration

[Español](AISLAMIENTO.es.md) · [Security](SECURITY.md)

Every `Persona` belongs to a JWT-authenticated user (`PROPIETARIO_USUARIO_ID`). Companies are legal persons with related details and inherit the ownership of `Persona`. The request cannot choose its owner. All read/list/update operations are scoped in SQL; unauthorized IDs return 404 for non-admin users. A JWT-validated global `Administrador` can read and modify records across owners, while respecting business constraints. Multi-organization memberships and organization-admin roles are a separate future feature.

**Legacy records:** the Clientes migration adds a nullable owner column. Existing clients are retained with `NULL` and invisible to non-admin users until a privileged operator maps each record to its verified Auth user; global Administrators may review them for reconciliation. Do not assign them to an arbitrary account. Back up Orqelith-only databases before applying migrations; inspect SQL targets manually and review references from Cobros. See [Spanish instructions](AISLAMIENTO.es.md) for explicit SQL review and assignment examples.

**Legacy authentication:** existing refresh tokens without `SESION_ID` cannot be used after the Auth migration; users must log in again. Data is retained, not deleted.
