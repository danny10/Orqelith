import { describe, expect, it } from 'vitest';
import { auditDate, auditLabel, auditValue } from './organization-audit.component';
describe('Presentación y fechas de auditoría',()=>{
 it('retains local time and inclusive day bounds',()=>{expect(auditDate('2026-11-24','',false)).toBe(new Date(2026,10,24,0,0,0,0).toISOString());expect(auditDate('2026-11-24','',true)).toBe(new Date(2026,10,24,23,59,59,999).toISOString());});
 it('rejects invalid dates and times',()=>{expect(auditDate('2026-02-30','',false)).toBeUndefined();expect(auditDate('2026-02-28','25:00',true)).toBeUndefined();});
 it('formats automatic suspension without changing technical values',()=>{expect(auditLabel('SuspendidoPorOrganizacion')).toBe('Suspendido por organización');expect(auditValue('SuspendidoPorOrganizacion','true')).toBe('Sí');expect(auditValue('SuspendidoPorOrganizacion','false')).toBe('No');expect(auditValue('Other','false')).toBe('false');});
 it('formats known audit values without changing unknown technical keys',()=>{expect(auditLabel('ORGANIZACION_DESACTIVADA')).toBe('Organización desactivada');expect(auditLabel('NUEVO_EVENTO')).toBe('NUEVO_EVENTO');expect(auditValue('Activa','false')).toBe('Inactivo/a');});
});
