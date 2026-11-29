> **Current E1-R9 / E6 status (2026-11-29):** 12/12 blocks and 40/40 P01–P03 requests passed; 551/551 non-SQL automated tests. See [record and pending items](VALIDACION-E1-R9.md). C# formatting and clean E5 source Gitleaks scan passed; original installation updated, 34/34 migrations and local startup confirmed. Earlier figures are historical. Hosted CI, Git history scan, CodeQL, isolated SQL tests, clean install and production remain pending.

# End-to-end concurrency — E1-P3 acceptance

[Español](CONCURRENCY-ACCEPTANCE.es.md) · [Commercial](CONCURRENCY-COMMERCIAL.md) · [Administrative](CONCURRENCY-ADMINISTRATIVE.md)

## Scope and criteria

E1-P1 V4 and E1-P2 V3 passed the developer's technical commands. Functional acceptance remains pending. E1-P3 integrates administrative conflict feedback, retains the original version and rejected non-secret drafts, and introduces no migrations, server HTTP contract changes, dependency changes or financial logic changes. The candidate must pass the actual tools before the validation and local Git copies are synchronized. Do not publish or migrate original databases during testing.

HTTP 409 may represent a stale version or another business conflict. Show ProblemDetails through the corporate dialog without treating every 409 as concurrency. Never automatically replace a version, merge changes or replay a rejected write. Block the rejected draft until it is closed and the current record is opened again. Preserve confirmation reasons for review. Never persist drafts to browser storage. Initial provisioning passwords are still discarded rather than retained in conflict drafts. Preserve the existing idempotent workflow request recovery for ambiguous network failures; do not equate those failures with a definitive 409.

## Reviewed write paths

| Resource / operation | Existing or E1 protection | Acceptance case |
|---|---|---|
| Organization details and individual/batch state | RowVersion and transaction; server-side state reevaluation | F02, F04 |
| Membership direct/access edit, assignment and batch | E1-P2 SQL RowVersion, authorization and transaction | F03 |
| Enterprise account data and state | Identity ConcurrencyStamp; E1-P2 batch selection | F03 |
| Personal account state | Identity ConcurrencyStamp and account checks | F07 |
| Personal space | GUID Version with ConcurrencyCheck | F07 |
| Structure units | GUID Version with ConcurrencyCheck | F05 |
| Branch assignment | Assignment version (null means absent), context validation | F05 |
| Module admission | GUID Version, context and permission checks | F05 |
| Approval rules, requests and decisions | Rule/request/origin versions, request ID for idempotency, transactions | F06 |
| Person and Company | E1-P1 Person and Company detail RowVersion, atomic audit | P01 |
| Pending charge | E1-P1 conditional UPDATE by version, status and organization | P02 |
| Full and partial payment | Conditional balance, transaction, idempotency and Outbox; not a stale form edit | P02 |
| New records | Existing uniqueness, constraints and transactions; no token for a nonexistent record | F02–F07, P01–P02 |
| MFA, password, email, sessions, context | Existing server-state security operations and Identity concurrency; contracts unchanged | F01, F08 |
| Roles and profile | Reviewed catalog/profile endpoints are read-only | F01 |

This inventory identifies the controls found in the source; it does not certify every possible race interleaving. Server authorization is independent of Angular guards. Do not replace financial transactions or security checks with client versions. Repository hardening and asymmetric JWT signing remain outside E1.

## Single functional acceptance campaign

1. Require successful E1-P3 technical validation and retain the locally generated final formatted ZIP and manifest. Do not test an unvalidated candidate.
2. Run only the validation copy against three **isolated acceptance databases**, never original databases. Use synthetic records and private local configuration. Verify the process variables `AUTH_DB_CONNECTION_STRING`, `CLIENTES_DB_CONNECTION_STRING` and `COBROS_DB_CONNECTION_STRING` without revealing credentials. EF factories can fall back to original database names when variables are absent. Never run database update without confirming destinations. Do not use `SETUP_WINDOWS.ps1 -AllowExisting` for this campaign. For fresh databases, apply the 34 migrations (Auth 18, Clientes 7, Cobros 9) only there and bootstrap Global with `scripts/CREAR_ADMIN_GLOBAL_LOCAL.ps1` while Auth is stopped. Retain the isolated connection variables in the process launching APIs with `scripts/INICIAR_LOCAL.ps1`. Start Angular in `frontend` with `npm.cmd ci` and `npm.cmd start`.
3. Use two independent browser profiles, not tabs sharing session credentials. Use two authorized test administrators or independent sessions of the same account if permitted. Use the proper test requesters/reviewers for approvals. Do not edit the last administrator or suspend a real organization. Open both forms/confirmations before the first actor saves.
4. Record each result, redacted screenshot, package version, HTTP status and observed change. Inspect DevTools Network without exporting JWTs/cookies. Technical IDs and concurrency tokens are not UI table columns. Close and reopen the record from the refreshed list rather than using F5 to recover from conflicts.

## Angular cases F01–F08

| Case | Steps and expected result |
|---|---|
| F01 — Access | Global login with real MFA, administrative provisioning, mandatory initial password change, organization selection, profile and sessions. Security and permissions unchanged, no technical IDs or unexpected logout on view refresh. |
| F02 — Organization | Create test organization A with two administrators. Both edit the same record; first saves, second submits stale version. First value persists; second gets a dialog with retained blocked draft. Close/reload and save a fresh edit successfully without F5. |
| F03 — Users/memberships | Create test operators, edit one membership in both profiles; test a stale batch after another edit and stale account-state selection after account data changes. Reject stale writes atomically; retain reason/selection/role/permissions for review; refresh list on close. Last administrator protected; manual account blocks preserved; revoke sessions where required. |
| F04 — Organization state | Use expendable organization B. Open state confirmation in both profiles, change details/state in A, then confirm B's old selection. Conflict and reason available for review; refresh selection; other organization access preserved. Restore state using a fresh read. |
| F05 — Structure/modules | Create branch, department and cost center. Race unit edits and branch assignment changes. Race module pause/resume confirmations. Reject stale writes or block them locally, preserve drafts and previously authorized operations, allow valid fresh changes. |
| F06 — Approvals | Create rule with valid reviewers, race rule edits and two authorized decisions on the same request. Verify supported linked reissue and existing network-failure recovery. First change survives; rejected draft blocked, no automatic 409 replay, no financial execution. |
| F07 — Personal | Race personal-account state confirmations and personal-space name edits in independent sessions. Keep rejected reason/name for review, preserve first change and prevent enterprise access from personal account. |
| F08 — Security/visual regression | Operator/read-only menus and access, unauthorized organizations, context switch/logout with dialog open, paging/filtering/background refresh/audit. No cross-organization data or expanded permissions; no stale modal exposure, unexpected page reloads, transient errors on close, or loss of Emerald styling. |

## Postman: commercial coverage without an Angular UI

Import the current 207-request collection and example environment from `postman/`. Refer to [TESTING-GUIDE.md](../postman/TESTING-GUIDE.md) for variables. Do not run the whole collection. Set `confirmarValidacion=BD_AISLADA_VERIFICADA` only after confirming isolated destinations. Enter credentials and TOTP locally; do not publish populated environments. Reuse the same idempotency key for retries of the same attempt.

- **Preparation:** 00.01–00.06; use 01.01–01.03 only to initialize MFA on a fresh Global account, otherwise start at 01.04. Complete login and organization context via 02.01–02.03 using fresh synthetic data or the IDs of an existing acceptance organization. Do not duplicate Angular provisioning.
- **P01 — Clients:** run 03.01–03.08d in collection order. Stale 03.05a and 03.08a/b return 409; missing 03.05b and 03.08c return 400; 03.05c and 03.08d return 200 and preserve first changes and versions.
- **P02 — Charges/payments:** run 04.01–04.18 including 04.17a/b/c in order. Verify balance 500000 → 300000 → 0, exactly two movements for the paid charge, overpayment 409, idempotency without duplication, valid pending-charge edit, stale 409, missing version 400 and final GET preserving data and balance.
- **P03 — API isolation:** authenticate Admin A and select A using the test account values in 05.09–05.10. Create/query a person in B with Global in B (12.02–12.03); record `personaBId` and its current version. Execute 18.04 with valid A credentials and a valid B version: 404; query as Global B to verify no change. Add 18.05–18.07 only when the corresponding B resources exist. Do not duplicate rate-limit probes or disruptive recovery scenarios.

If a stale operation is prevented by Angular before submission, record the guard and existing SQL test; use Postman for that administrative endpoint only when the contract still lacks evidence. Automated tests do not replace F01–F08 and P01–P03.

## Closure

Do not close ORQ-AUD-002 on a candidate. Require format/lint, builds, xUnit, isolated SQL, Vitest, EF models, dependency audits and secret scans, recorded functional acceptance, backups and explicit approval, one PR with CI and merge, and original synchronization only with verified database destinations and rollback plan. Never delete data or revert migrations without compatible code and backups. E2/E3 remain pending.

## Draft recovery: R1 package

Applies to organization business information and editing an existing personal space. Other forms retain their existing concurrency block and recovery behavior pending their specific integration. Shared conflict dialogs receive spacing and font adjustments. No backend or schema changes.

1. Open the same record in two sessions before saving. In A change the name; in B change the name and an independent field (e.g. organization phone). Save A, then B. B must retain its draft and block Save.
2. Close the alert and open Review differences. Dismiss the comparison without choosing: the draft and block remain. Reopen and select the saved name. Continue editing: A's name and B's phone remain, with no write. Save explicitly and verify both values.
3. Repeat with the draft choice and independent edits; no decision is required for non-conflicting fields. Country/region/city and identification type/number are atomic groups.
4. Change the record again in A during review in B. A subsequent explicit save from B must detect a new conflict; no automatic write retry. A response from a different context must not modify the draft.
5. Repeat with the name of an existing personal space. A concurrent creation is not converted into an update automatically. Restore test data afterwards.
6. Check navigation, dark mode, keyboard, long text, and narrow screens. Verify that success dialogs and existing permissions are unchanged.

R1 is not full acceptance. Memberships, batches, structure, branches, modules, workflows, accounts and sensitive operations still require their specific integration. No extra Postman checks are needed for this UI package; the commercial acceptance plan remains.

## Edit recovery: R2 package

Structure: edit the same existing unit in two sessions. A changes its name, B changes its name and/or state and enters a reason. After a 409, review differences; keep the reason, resolve competing names and explicitly reconfirm a requested state change. Continuing editing does not write. Save against the reviewed version; a new conflict must block again. A unit missing from the queried page remains blocked; never substitute another record. Conflicting creates are not converted into edits.

Branch assignments and personal accounts: open the same action on the same record in two sessions. A confirms first. B keeps the reason and reviews the current state. If the desired state already exists, do not reverse or resend the operation. If the action remains eligible and the state has not changed, explicitly select the intended change, then confirm separately with the reviewed version. Selecting the current state keeps the action blocked until cancelled or reviewed again. A missing or ineligible record cannot be reauthorized. Provisioning passwords are not retained in recovery.

Repeat review cancellation, context switch during a read and another conflict on save. Do not use critical accounts for state tests. R2 does not close acceptance: membership, permissions, batch operations, enterprise state, modules and workflows still need integration, followed by the functional campaign. No migration, endpoint, dependency or Postman change.

## Cross-cutting recovery: R3

Users and memberships: edit the same account in two sessions and check independent fields are preserved. Identity document country/type/number and residence are grouped. Access editing requires an explicit choice of the entire role, permission and state group; never automatically union permissions. Closing review preserves the draft. Confirm the reviewed version separately. A missing or unauthorized record stays blocked.

Membership, assignment and account batches: retain the reason and original selection, reload current state, explicitly reconfirm all selected records and confirm in the final dialog. Never silently shrink or expand the selection. If an entry is ineligible, missing or already assigned to the destination, keep the batch blocked rather than submitting a partial batch. Explicit discard permits a new intentional operation. Test individual and grouped selection, authorization, filtering, cancellation and another 409.

Enterprise states: use noncritical test organizations. Review the states, recalculate the impact before reconfirmation and preserve the reason. If any organization has already reached the desired state, keep the batch blocked. Never reverse an already applied state change.

Modules: pause/resume admissions using two sessions; retain the reason and confirm separately against the reviewed version. Do not invert or repeat an already applied action. Existing operations and permissions are unchanged.

Workflows: merge independent rule text and explicitly review reviewers and state together without displaying internal identifiers. A decision must not move to another stage, reviewer or request. Keep ambiguous submissions or identifier conflicts blocked; do not change their idempotent payload. Only an explicit stale-rule rejection permits reviewing the currently authorized rule and reconfirming with the same identifier. Test single- and two-stage approval, authorization, reissue and cancellation. A conflicting rule creation is not converted into an update.

Common: repeat a second 409, cancel review, lose permissions and switch context during the read. Drafts and secrets are not persisted in browser storage. Preserve prior scenarios; perform the final functional acceptance, using Postman only for necessary HTTP and commercial coverage without a UI. R3 does not modify backend, migrations or dependencies.


## Organization detail read-only refresh (R4)

After resolving a conflict and saving in B, return to A in read-only mode. Verify that the detail updates without F5 or a loading indicator; the shared mechanism refreshes every 60 seconds in the foreground and on focus, with a 10-second event throttle. Open A for editing before saving B and verify that the draft and its original version remain unchanged; a stale write must still return 409. Refresh never writes. No backend or migration changes.


## E1-R5 — Membership recovery and shared presentation (candidate)

- In the existing validation environment, open the same operator membership and another eligible membership in a batch in both sessions. A changes only the first; B submits the stale batch. Verify no partial write occurred.
- Choose Review differences in B. Each original selection must show its current state; an already completed operation must not be submitted again. Confirm the review and verify that the operation editor reopens directly with the original reason and no automatic write.
- A newly confirmed selection cannot add unrelated memberships. Submit only pending records or cancel. An all-completed batch cannot be submitted. If a resource, authorization or version is missing, keep the operation blocked and explain this in the modal. Do not broaden the scope to retrieve rows missing from a filtered page.
- Access editing reopens directly with selected values after review. Permission descriptions identify their module without automatically combining privileges.
- Account editing fetches a fresh projection of the exact account and organization. Preserve actual stored fields; do not infer missing historical personal data. Explain incomplete data without showing all validation errors on entry. Refuse to open an ambiguous or unauthorized account.
- Check the shared native checkbox appearance in tables, forms and dialogs: unchecked, checked, mixed, disabled, keyboard focus and forced colors. Preserve selection semantics and events.

Pending: prefill and direct recovery review for other modules. This candidate is not functional approval and does not modify backend, migrations, original project or remote repository.

## E1-R6 — Cross-cutting recovery lifecycle and presentation (candidate)

These rules supersede earlier instructions about residual panels, already completed operations and recovery confirmations. HTTP contracts, migrations, dependencies and server authorization rules are unchanged.

- Editing: load the persisted values of the exact record. Business information and personal space use their current projections; accounts use the exact projection lookup introduced in R5; units and rules use the current row's fields. Do not infer missing historical personal data from display names. The audit reason is new for each operation except explicit recovery of the same attempt.
- Open unit, space, rule and sensitive-action editors in two sessions. B's editor must temporarily close before review opens; suspension must not destroy the draft. Resolve only actual conflicts, return directly to the editor, and verify that no write occurs before explicit confirmation. Compatible fields require no redundant comparison dialog.
- Desired state already reached: for organizations, memberships, modules, assignments and personal accounts, read current state first after 409. If all actions are already complete, display a single informational dialog without choices or an empty form and refresh on dismissal. Never invert or resend the action. An approval decision whose stage, status or reviewer changed must not be moved to another stage or resubmitted.
- Mixed batch: A processes one of the originally selected records; B receives 409. Completed records require no redundant choice. Review pending records and reopen confirmation with the retained reason and reviewed scope. The new write requires explicit confirmation, excludes completed records and never includes resources outside the original selection. A missing or unauthorized resource must not result in partial execution of the rejected batch. For a temporary read failure, offer retry or discard in a dialog, without retrying writes.
- Cancel or close: verify table, indicator and selection refresh without F5. No recovery panels or residual buttons over user, organization or module lists. Data editors retain access to review while a blocked draft can still be reviewed.
- Native 16 px Emerald checkboxes: verify independent multi-selection, focus, forced colors, mixed and disabled states. New membership operations start unchecked. Recovery retains only the previous explicit selection. Organization assignment keeps radio selection because only one source per user is allowed. Account operations use explicitly selected accounts from the list.
- In particular, verify authorization loss, context switch, a second 409, cancellation, mixed and all-completed batches, and approval stage changes. Commercial checks P01–P03 and remaining functional acceptance are still pending. Reuse existing local validation databases; do not prepare another environment.

## E1-R7 — Personal space and Emerald controls (candidate)

- Specific concurrent creation exception: when POST for the authenticated user's personal space returns 409, suspend the editor and read that user's space. If names differ, present explicit comparison choices. Choosing the current or identical name ends without writing. Choosing the proposal converts the draft to an edit of the same space with its current version and requires a separate Save. Never retry POST or overwrite automatically. If the read does not return the expected owner's versioned space, keep the draft blocked. Other creations, state changes and financial operations retain their prior rules.
- Native checkboxes and radios: 14 px visual indicator, 24 px interactive target, keyboard selection, checked/mixed/disabled states and visible focus. The comparison dialog retains Angular Material and uses the same native radio controls as other forms. Multiple-selection semantics and state rules are unchanged. Forced colors use the system's native presentation.
- Agreed remaining scope: personal account state; two-stage approval; persisted account edit prefill; mixed batch; all-completed batch; isolation on organization switch; Postman P01–P03. Revalidate personal space and appearance only after applying this fix. Do not create another database or administrator or repeat the approved campaign. JWT, idle timeout and session duration remain unchanged.
- This candidate is not technical or functional approval. Retain the R6 baseline and incremental manifest; validate before synchronizing the original project or publishing.

## E1-R7 V2 — Final personal space conflict resolution (candidate)

- Supersedes only the R7 concurrent creation and edit flow for the personal space name. The operation conflict notice is displayed first; reviewing differences closes the notice and reads the current version of the authenticated owner's space. If names differ, the comparator starts with no selection and offers Apply selection instead of Continue editing.
- Confirming the current name keeps the record without a write; confirming the proposal issues a single versioned update, without reopening the editor or repeating POST. If names match, reviewing refreshes the state without a write. Closing the comparator keeps the draft blocked. Another 409 requires a new explicit decision. Results from another account or session are discarded; server authorization is unchanged.
- The shared comparator retains its previous default behavior. Direct application after explicit selection is enabled only for personal space. Other flows, R7 Emerald styles, dependencies, migrations and sessions are unchanged. Acceptance scope is not expanded. Validate in the existing environment and do not publish until approved.

## E1-R8 — Organization state recovery (candidate)

- Impact preview can return 409 for a business rule as well as a stale version. An inactive organization needs an enabled company administrator or one suspended by organization. If that prerequisite is missing, show the server detail in one result dialog; never open a field comparator or activate the organization automatically. Do not create accounts to bypass this protection.
- Mixed organization selection is allowed. Reactivate targets only selected inactive organizations; Deactivate targets only selected active organizations. Counts indicate targets per action; impact and reason must be confirmed before writing.
- After 409, look up only the original explicit IDs using the optional `ids` filter on `POST /api/organizaciones/listar` (1–100 distinct non-empty GUIDs). Existing Global Administrator and MFA authorization remains mandatory. No per-record requests or dependence on the visual page/filter. Existing consumers and SQL schema are unchanged.
- If all targets already reached the requested state, show Operation already completed without another write. If pending targets remain and the version or target set changed, recalculate impact and open confirmation only for those targets, preserving the reason. Never add targets or reverse intent. Never automatically retry a write. Stop the whole batch if a resource, authorization or version is missing. On transient read failure, offer explicit read retry or discard, without writing. If versions and states are unchanged, present the original rejection; no radio comparator. Cancel or close a terminal result to clear the selection and refresh the list.
- Functional scope: Personal space, checkbox/radio appearance, personal accounts, two-stage approvals and user prefill were observed/approved during R7 V2 acceptance; preserve those outcomes. Revalidate only the two corrected batch operation blocks, complete the remaining permission isolation and agreed Postman P01–P03. Demo Orqelith B was shown inactive with zero users; do not assume it is eligible for reactivation. Verify eligibility rejection and use an existing test organization with a viable administrator for the already-completed operation scenario; do not affect critical accounts.
- No migrations, new databases or administrators are required. Final acceptance remains pending execution on the validation PC. Do not publish or modify the original project.

## E1-R9 — Row selection

Requested during R8 acceptance. Organization and user tables toggle the existing checkbox
from non-interactive row cells. Multiple selection and disabled-state restrictions remain
unchanged. Buttons, links and other controls retain their behavior. Dialogs, forms and
tables without selection are excluded. The shared directive can be reused in future
selection tables. No API contract changes or additional acceptance blocks.
