# Why microservices instead of a modular monolith?

Tramavirel separates identity, customer management, and collection/payment workflows into three bounded contexts and databases, with a small shared contracts project. This provides deliberate decoupling and an opportunity to demonstrate service integration. It does not mean microservices are inherently superior: for a small MVP, a modular monolith is simpler and cheaper to deploy and operate. The decision will be revisited based on real scaling and maintenance evidence.

Auth downtime fails closed: business services cannot authorize users without current session and membership validation. Clientes downtime blocks new Cobro creation because it cannot establish customer ownership. SQL downtime aborts writes rather than leaving unconfirmed partial payments; retries must respect idempotency.

Local development does not simulate high availability. Production planning includes bounded timeouts, metrics, tracing, circuit breakers, cautiously scoped retries, backups/restore exercises, secret rotation and TLS/service identities. These are deployment requirements, not current production claims.
