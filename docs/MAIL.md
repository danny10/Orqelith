# Mail — status and limits

SMTP and Mailpit are not installation prerequisites. The `SmtpEmailDelivery` adapter exists, but `Mail:SecurityFlowsEnabled` defaults to false; real delivery is not operational/verified. Do not enable this flag to run the tests. First Global is created offline; enterprise/personal accounts use administrative activation (`enviarInvitacion=false`), initial password and mandatory password change. Confirmation delivery, invitation resend and reset reject calls while mail is disabled. Confirmation endpoint validates Identity tokens; invalid token returns 401. Never invent tokens or modify SQL. Future mail enablement requires a provider, private config, TLS, verified sender and end-to-end tests; out of scope. `--dev-confirm-email` is a Development-only offline utility, not a public API or prerequisite for the new flow.

[Setup](SETUP.md) · [Postman](POSTMAN.md)
