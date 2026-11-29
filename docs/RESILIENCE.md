# Resilience and hosting evolution — Tramavirel

[Español](RESILIENCIA.es.md) · [Architecture decisions](ARCHITECTURE-DECISIONS.md)

## What the current code does

1. **Clientes outage during charge creation:** `ClientesApiClient` has a 10-second timeout and reports dependency errors. The new charge is not persisted because customer validation comes before saving.
2. **Auth outage during authenticated requests:** Clientes and Cobros reject access after failing live-session validation (HTTP timeout 5 seconds). `/health` only confirms process liveness, not dependency readiness.
3. **SQL Server outage:** dependent requests fail. Local SQL transactions for payments prevent partial balance/payment commits; no distributed transaction coordinator or message broker is currently used.
4. `Idempotency-Key` UUID is required for charges and payments; retries with the same key/payload do not record duplicates.

## Intended production enhancements

- **Infrastructure:** TLS, managed secrets, separate least-privilege DB credentials, tested backup/restore, HA as justified by service objectives.
- **Observability:** metrics, central structured logs, distributed tracing, alerts and distinct readiness versus liveness checks.
- **HTTP resilience:** explicit timeouts, circuit breakers, jittered retries only for safe/idempotent requests, load isolation; never retry financial mutations blindly.
- **Session validation:** scale Auth and SQL as a high-availability dependency, then evaluate secure distributed validation/caching tradeoffs rather than weakening revocation semantics.
- **Events:** introduce outbox/inbox and deduplication before event-driven workflows require messaging.
- **Security:** organization-scoped membership, audit logs, trusted proxy configuration, key rotation and security reviews.

## Why not implement all of that on a local-only backend?

The project currently has no measured production traffic, availability targets, managed infrastructure or operational on-call. Premature gateways, brokers and distributed resiliency frameworks would increase complexity and failure modes without demonstrated benefit. The critical invariants are implemented first: identity, ownership, transactions and idempotency. Local hosting is not a security boundary: production-grade controls are mandatory before exposing live customer data.
