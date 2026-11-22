# Frontend Angular — instrucciones recuperadas y alcance confirmado

[English](FRONTEND.md)

**Todavía no implementado.** Estas son las instrucciones conocidas para comenzar **después de GitHub y la postulación**. Son requisitos funcionales, no un diseño visual final.

1. **Angular profesional** (se habló de Angular 22 como objetivo), diseño responsive y mantenimiento por componentes reutilizables; estructura por módulos de dominio y servicios compartidos.
2. **Consumir el backend actual, sin romper sus contratos**: login, refresh/JWT, MFA, contexto de organización, usuarios/roles/permisos, personas, empresas, cobros, pagos, abonos, saldos e historial.
3. **Seguridad:** rutas protegidas, guards según permisos y organización, interceptores, logout, manejo de expiración/revocación, no exponer secretos JWT ni DB en frontend.
4. **Listados:** **POST con JSON** para búsqueda/filtros/orden/paginación; no regresar a exponer filtros avanzados en la URL. Usar `GET` solo en consultas individuales existentes.
5. **Realtime:** escuchar `entity.changed` a través de SignalR, reconectar cuando proceda, recuperar datos mediante API con autorización, cortar al revocar sesión y al cambiar contexto.
6. **UX:** formularios validados, estados vacíos, carga/errores, notificaciones útiles, componentes compartidos y experiencia responsive.
7. **Proceso de desarrollo:** iteraciones por funcionalidades y **pull requests** sucesivos al GitHub, pruebas y revisión antes de cada incremento.
8. **Después:** ampliar módulos (inventario/ventas/facturación/reportes/agenda médica) y construir una app móvil híbrida.

**No consta una decisión final verificable** sobre paleta de colores, biblioteca de UI (Material, PrimeNG, etc.), tipografía, estructura exacta del dashboard o mockups. Esos detalles no se inventan ni se presentan como instrucciones ya confirmadas.
