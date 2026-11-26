# Sesiones de Angular — transporte actualizado

El refresh se recibe exclusivamente en cookie HttpOnly, SameSite=Strict y Secure en producción. El access JWT breve y el contexto permanecen en sessionStorage; se elimina la clave anterior. Se requiere login al instalar. No se guardan credenciales refresh en JS. Véase [seguridad y criterios de aceptación](../../docs/HARDENING.es.md) para despliegue, limitaciones, pruebas de Ctrl+R, rotación y revocación.
