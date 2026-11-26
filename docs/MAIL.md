# Email: development Mailpit and real-provider SMTP

[Español](MAIL.es.md) · [Index](INDEX.md)

## Current status

`OrqelithAuth/Modules/Auth/Services/SmtpEmailDelivery.cs` supports **two modes** behind one controller-facing interface:

| Mode | Environment | Host/port | Security | Status |
|---|---|---|---|---|
| `Mailpit` | Development only | `127.0.0.1:1025` | No TLS (local loopback) | Integration prepared; binary not yet installed |
| `Smtp` | Real provider | Usually 587 | STARTTLS required | Ready for configuration; no provider connected |

Select using `Mail:Mode` in **private** configuration. Both providers have separate settings. Never commit `Mail:Smtp:Password`.

## Optional Mailpit executable (no Docker/WSL)

1. Download Windows AMD64 from https://github.com/axllent/mailpit/releases/latest, extract to `C:\Mailpit`.
2. Run `C:\Mailpit\mailpit.exe --listen 127.0.0.1:8025 --smtp 127.0.0.1:1025`.
3. Open http://localhost:8025. Run Auth in Development with `Mail:Mode=Mailpit`.
4. Register a new test user, call `POST /api/auth/email/enviar-confirmacion` with **that user's JWT**, and retrieve the `UsuarioId` and confirmation token from the message for Postman 09-04.
5. For reset, request recovery via 09-05, retrieve the message and use its token/ID in 09-06. Use a throwaway account: password reset changes credentials and revokes sessions.

Already-confirmed accounts will not generate a new confirmation token. Mailpit **captures** email; it never delivers real messages. Do not expose ports 1025/8025 to the Internet.

## Future SMTP provider

Use a provider supporting **STARTTLS** (typically port 587). In Auth-only private environment configuration:

```text
Mail__Mode=Smtp
Mail__Smtp__Host=smtp.provider.example
Mail__Smtp__Port=587
Mail__Smtp__From=no-reply@verified-domain.example
Mail__Smtp__Username=account
Mail__Smtp__Password=SECRET_CONFIGURED_OUTSIDE_GIT
```

The From address must be verified. Providers requiring implicit TLS-only (465) or OAuth2 may need a different adapter; arbitrary SMTP compatibility is not claimed.

## Without email for now

Login, customers and payments remain available, but do not count the email-token Postman scenarios as passing. The offline `--dev-confirm-email` option is restricted to Development and requires out-of-band email-ownership verification; it is **not** a public endpoint or production workflow.
