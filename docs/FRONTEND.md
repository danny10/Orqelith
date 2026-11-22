# Future Angular frontend — confirmed requirements

[Español](FRONTEND.es.md)

**Not implemented yet.** Build after backend GitHub publication and portfolio/Alignerr submission.

- Professional responsive Angular SPA (Angular 22 was discussed as a target; validate supported version when starting), reusable domain components and shared services.
- Integrate **current** APIs for login/JWT refresh/TOTP MFA, tenant selection, users/roles/permissions, individual/business customers, charges, installments, payments, balances and ledger.
- Security: route guards, permission and tenant-aware navigation, HTTP interceptors, safe expiration/revocation handling, no server secrets in the browser.
- Advanced listings use **POST+JSON** search/filter/sort/pagination, not query-string-based filters; existing GET-by-ID remains unchanged.
- SignalR `entity.changed` with authorized tenant connections, controlled reconnection, REST refresh and logout/session-revocation handling.
- Validation, loading and error states, responsive UX, incremental PR-based delivery.
- Later: commerce, inventory, invoicing, reports, health scheduling/records and hybrid mobile app.

**Not confirmed:** exact visual design, colors, UI component library, typography, dashboard layout or screen mocks. Do not present guesses as agreed requirements.

## Angular integration guardrails

- Follow the [shared API contract](API.md) for pagination (maximum page size 100) and responses; verify actual JSON names in Swagger.
- Handle `429` (throttle) separately from `401` authentication, `403` authorization and `404` missing/out-of-scope resources. Avoid aggressive retries on `429`.
- Do not grant abilities based solely on role names. Use authorized claims/context and let the backend revalidate `sid`, `org_id`, MFA and permissions.
- Subscribe to the SignalR transport event `entity.changed`, interpret its `Tipo`, and refresh from authenticated REST; notifications are not durable ledger records.

Frontend guards complement server-side authorization; they do not make the current rate limits production-calibrated.
