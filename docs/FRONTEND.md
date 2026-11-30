# Angular administration frontend

[Español](FRONTEND.es.md) · [Index](INDEX.md)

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
| Primary action | `#059669` |
| Planned module headers | `#C5D5CE` |

- One green band per table: column header; titles and counts outside the table. Nested tables retain only the column header. Do not expose GUIDs or technical identifiers as user-facing data.
- Dialogs use a centered, bold white title and an operation-appropriate icon; content lighter than the page without pure white. Preserve dismissal, validation, confirmation and risk actions.
- Backend-available cards have white text on Emerald; planned cards use dark text on a neutral shade. Color represents backend availability, not permissions or admission state.
- Reuse `orq-data-table`, `table-wrap`, `orq-filter-panel`, `CatalogSelectComponent`, `PaginationComponent`, `StatusPillComponent`, `page-preferences`, `foregroundRefreshEvents`, `NotificationService` and `CorporateToastComponent`. Support dark mode and responsive layout.
- Server-side pagination follows the contract; no paginator in audit detail or selection forms. Silent refresh preserves filters, focus and page without F5 or polling-based session renewal. Transient results use the corporate toast; confirmations remain dialogs. Closing must not write or flash validation errors.

## Security and integration

In-memory access token and HttpOnly refresh. Guards support UX; APIs enforce session, tenant and permissions. Handle 401, 403, 404, 409 and 429 without aggressive retries. No client secrets or unsafe HTML. Commercial listings use POST JSON; newer administration lists may use GET query parameters as contracted. Clientes and Cobros APIs publish SignalR notifications through `/hubs/tenant`; Angular administration refreshes lists silently using foreground events. SignalR notifications do not replace reading persisted state.

## Development and formatting

From `frontend`: `npm.cmd ci` for clean installations only; `npm.cmd start` (4200). APIs on 5101–5103. Source format: two spaces, `printWidth: 100`, single quotes, trailing comma `all`, HTML sensitivity `strict`, embedded formatting `off`. Protect generated catalogs and lockfile. `npm.cmd run format:check`, `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test`. Permanent Prettier configuration locally confirmed on November 27; hooks and CI format gate present; verify editor settings. Embedded templates may retain long lines.

See [testing](TESTING.md) and [development](DEVELOPMENT.md).
