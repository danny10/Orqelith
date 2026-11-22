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
