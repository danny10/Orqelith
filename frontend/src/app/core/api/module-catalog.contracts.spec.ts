import { describe, expect, it } from 'vitest';
import {
  canConfigureAdmission,
  canSubmitAdmission,
  matchesModuleContext,
  ModuleContext,
  ModuleEntry,
  moduleAccessLabel,
  moduleActionLabel,
} from './module-catalog.contracts';

const context: ModuleContext = {
  organizacionId: 'abc',
  contextoId: 'xyz',
  puedeVerPlanificacion: false,
  puedeConfigurar: false,
  modulos: [],
};
const entry: ModuleEntry = {
  codigo: 'clientes',
  dominio: 'comercial',
  nombre: 'Clientes',
  descripcion: '',
  estado: 'backend_disponible',
  puedeConsultar: false,
  puedeModificar: false,
  admiteConfiguracion: true,
  admiteAltas: true,
  version: null,
  dependencias: [],
  acciones: [],
};

describe('Catálogo modular', () => {
  it('distingue permiso, pausa y disponibilidad operativa', () => {
    const a = { codigo: 'solicitar', nombre: 'Solicitar', autorizada: true, disponible: false };
    expect(moduleActionLabel(a)).toBe('Altas pausadas');
    expect(moduleActionLabel({ ...a, disponible: true })).toBe('Disponible');
    expect(moduleActionLabel({ ...a, autorizada: false, disponible: true })).toBe('Sin permiso');
  });
  it('acepta únicamente el mismo contexto y organización', () => {
    expect(matchesModuleContext(context, 'ABC', 'XYZ')).toBe(true);
    expect(matchesModuleContext(context, 'otra', 'xyz')).toBe(false);
    expect(matchesModuleContext(context, 'abc', 'otro')).toBe(false);
    expect(matchesModuleContext({ ...context, contextoId: '' }, 'abc', 'xyz')).toBe(false);
  });
  it('nunca muestra un módulo planificado como operativo', () => {
    expect(moduleAccessLabel({ ...entry, estado: 'planificado', puedeModificar: true })).toBe(
      'No disponible',
    );
  });
  it('solo permite configurar capacidades soportadas con autorización del servidor', () => {
    expect(canConfigureAdmission(context, entry)).toBe(false);
    const admin = { ...context, puedeConfigurar: true };
    expect(canConfigureAdmission(admin, entry)).toBe(true);
    expect(canConfigureAdmission(admin, { ...entry, estado: 'planificado' })).toBe(false);
    expect(canConfigureAdmission(admin, { ...entry, admiteConfiguracion: false })).toBe(false);
  });
  it('distingue los cuatro permisos efectivos', () => {
    expect(moduleAccessLabel(entry)).toBe('Sin permiso operativo');
    expect(moduleAccessLabel({ ...entry, puedeConsultar: true })).toBe('Solo consulta');
    expect(moduleAccessLabel({ ...entry, puedeModificar: true })).toBe(
      'Escritura autorizada sin consulta',
    );
    expect(moduleAccessLabel({ ...entry, puedeConsultar: true, puedeModificar: true })).toBe(
      'Consulta y escritura autorizada',
    );
  });
});

describe('Confirmación vigente de admisión', () => {
  const admin = { ...context, puedeConfigurar: true, modulos: [entry] };
  const change = {
    organizacionId: 'abc',
    contextoId: 'xyz',
    admiteAltas: false,
    version: null,
    motivo: 'Prueba válida',
  };
  it('acepta una pausa válida en el contexto autorizado', () => {
    expect(canSubmitAdmission(admin, 'clientes', change)).toBe(true);
  });
  it('rechaza el contexto, permiso, módulo o versión obsoletos', () => {
    expect(canSubmitAdmission(admin, 'clientes', { ...change, contextoId: 'anterior' })).toBe(
      false,
    );
    expect(canSubmitAdmission(admin, 'clientes', { ...change, organizacionId: 'otra' })).toBe(
      false,
    );
    expect(canSubmitAdmission({ ...admin, puedeConfigurar: false }, 'clientes', change)).toBe(
      false,
    );
    expect(canSubmitAdmission(admin, 'desconocido', change)).toBe(false);
    expect(
      canSubmitAdmission(
        { ...admin, modulos: [{ ...entry, version: 'nueva' }] },
        'clientes',
        change,
      ),
    ).toBe(false);
  });
  it('no permite una operación repetida ni un motivo inválido', () => {
    expect(canSubmitAdmission(admin, 'clientes', { ...change, admiteAltas: true })).toBe(false);
    expect(canSubmitAdmission(admin, 'clientes', { ...change, motivo: '  a  ' })).toBe(false);
    expect(canSubmitAdmission(admin, 'clientes', { ...change, motivo: 'a'.repeat(501) })).toBe(
      false,
    );
  });
  it('permite reanudar con la versión vigente', () => {
    expect(
      canSubmitAdmission(
        { ...admin, modulos: [{ ...entry, admiteAltas: false, version: 'v2' }] },
        'clientes',
        { ...change, admiteAltas: true, version: 'v2' },
      ),
    ).toBe(true);
  });
});
