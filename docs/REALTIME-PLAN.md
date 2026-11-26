# Roadmap: real-time lists (Angular + SignalR)

[Español](REALTIME-PLAN.es.md)

**Not implemented yet.** WebSockets are not frontend-only: the server must publish events after committed SQL transactions. The proposed .NET integration is ASP.NET Core SignalR, which negotiates WebSockets or fallback transports.

Flow: authorized API update -> tenant-scoped SQL transaction commits -> minimal `persona.changed`/`cobro.changed` event -> SignalR organization group -> Angular updates the list or refetches the relevant page.

Security: validate JWT, active session and organization membership; derive tenant from trusted claims, not client-supplied group IDs. Do not push sensitive entity payloads; notify entity IDs/versions and refetch via authorized HTTP endpoints. Cover reconnect, revoked roles, token expiry, concurrency and duplicate events. For reliable cross-service delivery consider an outbox worker. Keep paginated HTTP lists; SignalR sends invalidation notifications, not the whole database.

Frontend and realtime remain a separate future phase after backend audit and GitHub publication.
