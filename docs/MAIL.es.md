# Correo: Mailpit en desarrollo y SMTP de proveedor real

[English](MAIL.md) · [Índice](INDEX.es.md)

## Estado actual

`OrqelithAuth/Modules/Auth/Services/SmtpEmailDelivery.cs` ofrece **dos modos configurables** y conserva la misma interfaz para los controladores:

| Modo | Entorno | Host/Puerto | Cifrado | Estado |
|---|---|---|---|---|
| `Mailpit` | Solo Development | `127.0.0.1:1025` | Sin TLS (loopback local) | Código listo, ejecutable todavía no instalado |
| `Smtp` | Proveedor externo | Normalmente 587 | STARTTLS obligatorio | Preparado para credenciales, sin proveedor contratado |

Para seleccionar uno usa `Mail:Mode` en una configuración **privada**. Los datos de ambos perfiles permanecen separados. Nunca publiques `Mail:Smtp:Password`.

## Opcional: Mailpit ejecutable (sin Docker ni WSL)

1. Descarga el binario Windows AMD64 de https://github.com/axllent/mailpit/releases/latest y extráelo en `C:\Mailpit`.
2. Ejecuta `C:\Mailpit\mailpit.exe --listen 127.0.0.1:8025 --smtp 127.0.0.1:1025`.
3. Abre http://localhost:8025. Inicia Auth en Development con `Mail:Mode=Mailpit`.
4. Registra un usuario nuevo y usa el endpoint `POST /api/auth/email/enviar-confirmacion` con **su JWT**; abre el mensaje y copia `UsuarioId` y token al método 09-04 de Postman.
5. Para reset, solicita recuperación desde el método 09-05, abre el correo y utiliza token + usuario en 09-06. Utiliza solo una cuenta de prueba; reset modifica credenciales y revoca sesiones.

Las cuentas con correo ya confirmado no generan un nuevo token de confirmación. Mailpit intercepta mensajes; **no envía correos reales**. Evita exponer los puertos 1025/8025 a Internet.

## Proveedor SMTP real (más adelante)

La integración requiere un proveedor compatible con **STARTTLS** (ej. puerto 587). Configura variables de entorno del **Auth**:

```text
Mail__Mode=Smtp
Mail__Smtp__Host=smtp.proveedor.example
Mail__Smtp__Port=587
Mail__Smtp__From=no-reply@dominio-verificado.example
Mail__Smtp__Username=usuario
Mail__Smtp__Password=SECRET_CONFIGURED_OUTSIDE_GIT
```

El remitente debe estar permitido por el proveedor. Un proveedor que solo admita SMTPS implícito (465) u OAuth2 puede necesitar otro adaptador; no prometemos que cualquier SMTP se conecte sin cambios.

## Para desarrollo sin correo

Los endpoints de login, clientes y cobros siguen disponibles, pero no marques como completadas las pruebas que dependen de tokens enviados por SMTP. La confirmación offline de cuentas para escenarios de integración solo está disponible bajo `--dev-confirm-email` en Development y requiere verificar por separado que el usuario controla el correo; **no es una operación pública ni debe utilizarse en producción**.
