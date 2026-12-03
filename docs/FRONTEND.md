# Angular administration frontend

[Español](FRONTEND.es.md) · [Index](../README.md#documentation)

The administration phase is implemented and visually accepted. Angular, Material and CLI 22.3.0; installed TypeScript 6.0.3, Vitest 4.1.12 and reported Node 26.13.1. Standalone components, Signals, OnPush and shared HTTP services. See [API contracts](API.md).

## Scope

Login, MFA, profile, account security, sessions, organization and user administration, memberships and permissions, audit, module catalog, enterprise structure and assignments, personal accounts and space, approval rules and requests. Commercial Customers, Charges and Payments screens are not implemented yet.

## Approved Emerald design

| Reference token (light theme) | Value |
|---|---|
| Page background | `#E6EFEA` |
| Table, card and dialog surfaces | `#EEF6F2` |
| Fields | `#F3F7F5` |
| Corporate headers | `#065F46` |
| Primary action | `#047857` |
| Planned module headers | `#C5D5CE` |

- One green band per table: column header; titles and counts outside the table. Nested tables retain only the column header. Do not expose GUIDs or technical identifiers as user-facing data.
- Dialogs use a centered, bold white title and an operation-appropriate icon; content lighter than the page without pure white. Preserve dismissal, validation, confirmation and risk actions.
- Backend-available cards have white text on Emerald; planned cards use dark text on a neutral shade. Color represents backend availability, not permissions or admission state.
- Reuse `orq-data-table`, `table-wrap`, `orq-filter-panel`, `CatalogSelectComponent`, `PaginationComponent`, `StatusPillComponent`, `page-preferences`, `foregroundRefreshEvents`, `NotificationService` and `CorporateToastComponent`. Support dark mode and responsive layout.
- Server-side pagination follows the contract; no paginator in audit detail or selection forms. Silent refresh preserves filters, focus and page without F5 or polling-based session renewal. Transient results use the corporate toast; confirmations remain dialogs. Closing must not write or flash validation errors.

## Security and integration

In-memory access token and HttpOnly refresh. Guards support UX; APIs enforce session, tenant and permissions. Handle 401, 403, 404, 409 and 429 without aggressive retries. No client secrets or unsafe HTML. Commercial listings and documented administrative list/search operations use POST with JSON filters; GET remains for detail reads and other endpoints that define it. See the [current route inventory](API-ROUTES.md). Clientes and Cobros APIs publish SignalR notifications through `/hubs/tenant`; Angular administration refreshes lists silently using foreground events. SignalR notifications do not replace reading persisted state.

## Development and formatting

From `frontend`: `npm.cmd ci` for clean installations only; `npm.cmd start` (4200). APIs on 5101–5103. Source format: two spaces, `printWidth: 100`, single quotes, trailing comma `all`, HTML sensitivity `strict`, embedded formatting `off`. Protect generated catalogs and lockfile. `npm.cmd run format:check`, `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test`. Prettier configuration is maintained in `.prettierrc.json`; the pre-commit hook uses lint-staged and the frontend workflow runs `npm run format:check`. Verify local editor settings and consult the current [test results](TESTING.md). Embedded templates may retain long lines.

See [testing](TESTING.md) and [development](DEVELOPMENT.md).

## OpenAPI contract review

With the three JSON specifications exported from Swagger for the version under test (`auth.json`, `clientes.json`, `cobros.json`), run from `frontend`:

```powershell
npm.cmd run openapi:review -- "C:\path\specifications" "C:\path\new-review"
```

The output must be a new directory outside the repository. The command checks the application's `HttpClient` methods and routes against the specifications and generates review clients using `ng-openapi-gen` 1.1.0; existing DTOs and services remain in use. `frontend-contract-report.json` identifies mismatches; generation stops on a mismatch. This does not replace DTO, authorization, cookie and Postman validation against real services. Run using specifications for the same revision.

For subsequent checks, append the path of the prior approved review directory as a third argument. `contract-drift.json` reports changes to paths, DTO components and security definitions; a detected change stops generation. Keep review reports outside the repository, review changes and explicitly approve the three canonical JSON baseline files. Local execution does not change workflows; CI also runs this gate.

## Session and navigation

A Global Administrator without MFA enters Protect your account before administrative modules. Access tokens stay in memory; page reload uses HttpOnly refresh and browser storage retains non-secret identifiers only. Genuine authorization rejection is handled separately from transport interruptions. Context switching preserves session limits. Guards support navigation; the backend enforces authorization. Conflict handling preserves rejected non-secret drafts and selections for review, without automatically replaying stale writes.

See [session security](SECURITY-HARDENING.md) and [API contracts](API.md).

### Automated OpenAPI gate

The Frontend CI workflow runs the existing route tests, builds the three .NET services, exports their real Swagger specifications over loopback using disposable synthetic settings, and executes `openapi:review` with a reference. It never uses the working databases, production keys or SMTP. The hosts are stopped after each export. When the checked-in reference exists, CI must use all three approved `frontend/tools/openapi/baseline/{auth,clientes,cobros}.json` snapshots. A missing route, generation failure, incomplete reference or schema drift fails the check; intentional contract changes require reviewing the generated `current/` specifications and explicitly approving all three baseline files. CI does not rewrite the baseline, DTOs, or GitHub history. Only specifications and review reports/clients are uploaded; private runtime logs and synthetic keys are excluded. This gate detects changes in OpenAPI schemas, not full semantic equivalence of handwritten DTOs; continue real Postman and DTO tests. If no checked-in reference exists, the script uses the PR base or prior push commit (first parent when no base is supplied). A partial reference is rejected. CI results by commit are recorded in [testing](TESTING.md).
