export const PERMISSION_GROUPS = [
  {
    name: 'Cobros',
    icon: 'info' as const,
    items: [
      { key: 'cobros.read', label: 'Consultar cobros' },
      { key: 'cobros.write', label: 'Todos los permisos de escritura' },
      { key: 'cobros.create', label: 'Crear cobros' },
      { key: 'cobros.update', label: 'Modificar cobros' },
    ],
  },
  {
    name: 'Pagos',
    icon: 'key' as const,
    items: [
      { key: 'pagos.read', label: 'Consultar pagos' },
      { key: 'pagos.write', label: 'Todos los permisos de escritura' },
      { key: 'pagos.total', label: 'Registrar pago total' },
      { key: 'pagos.abono', label: 'Registrar abonos' },
    ],
  },
  {
    name: 'Aprobaciones',
    icon: 'key' as const,
    items: [
      { key: 'flujos.solicitar', label: 'Crear solicitudes' },
      { key: 'flujos.resolver', label: 'Resolver solicitudes asignadas' },
    ],
  },
] as const;
