import { describe, expect, it } from 'vitest';
import type { AuthTokens } from './contracts';
import {
  canReissue,
  admitsWorkflowRequests,
  allowedDecisions,
  canRequestRule,
  canReassignReviewer,
  validReviewers,
  ApprovalRequest,
  matchesWorkflowPage,
  workflowAccess,
} from './workflow.contracts';
const tokens = (p: string | string[], roles = ['Operador']): AuthTokens => ({
  userId: 'u',
  email: 'test@example.invalid',
  roles,
  organizationId: 'org',
  contextId: 'ctx',
  accessToken: `x.${btoa(JSON.stringify({ orq_permission: p }))}.x`,
  accessTokenExpiresAtUtc: '2026-11-27T00:00:00Z',
});
const row: ApprovalRequest = {
  id: 'r',
  reglaCodigo: 'A',
  reglaVersion: 'v',
  reglaNombre: 'Regla',
  titulo: 'T',
  motivo: 'Motivo',
  motivoResolucion: null,
  solicitanteId: 'u',
  responsableId: 'v',
  estado: 'pendiente',
  version: 'v1',
  creadaUtc: '2026-11-26T00:00:00Z',
  resueltaUtc: null,
  resueltaPor: null,
};
describe('workflow boundaries', () => {
  it('prevents duplicate reviewers and either reviewer from requesting', () => {
    const rule = {
      codigo: 'A',
      nombre: 'A',
      responsableId: 'v',
      segundoResponsableId: 'w',
      activa: true,
      version: '1',
    };
    expect(validReviewers('v', 'V')).toBe(false);
    expect(validReviewers('v', '')).toBe(true);
    expect(validReviewers('v', 'w')).toBe(true);
    expect(canRequestRule(rule, 'v')).toBe(false);
    expect(canRequestRule(rule, 'w')).toBe(false);
    expect(canRequestRule(rule, 'u')).toBe(true);
  });
  it('does not reassign an approval to the requester, next or former reviewer', () => {
    expect(canReassignReviewer({ ...row, siguienteResponsableId: 'w' }, 'w')).toBe(false);
    expect(canReassignReviewer({ ...row, primerAprobadorId: 'w' }, 'w')).toBe(false);
    expect(canReassignReviewer(row, 'u')).toBe(false);
    expect(canReassignReviewer(row, 'v')).toBe(false);
    expect(canReassignReviewer(row, 'z')).toBe(true);
  });
  it('requires explicit admission for new requests', () => {
    const page = { organizacionId: 'org', contextoId: 'ctx', pagina: 1, hayMas: false, items: [] };
    expect(admitsWorkflowRequests(page)).toBe(false);
    expect(admitsWorkflowRequests({ ...page, admiteSolicitudes: false })).toBe(false);
    expect(admitsWorkflowRequests({ ...page, admiteSolicitudes: true })).toBe(true);
    expect(admitsWorkflowRequests(null)).toBe(false);
  });
  it('keeps request and decision separate', () => {
    expect(workflowAccess(tokens('flujos.solicitar'))).toEqual({
      admin: false,
      request: true,
      resolve: false,
      access: true,
    });
    expect(workflowAccess(tokens('flujos.resolver')).request).toBe(false);
  });
  it('requires a context, actual grant and unrestricted identity', () => {
    expect(workflowAccess({ ...tokens('flujos.resolver'), contextId: null }).access).toBe(false);
    expect(workflowAccess({ ...tokens('flujos.resolver'), cuentaPersonal: true }).access).toBe(
      false,
    );
    expect(
      workflowAccess({ ...tokens('flujos.resolver'), cambioContrasenaPendiente: true }).access,
    ).toBe(false);
    expect(workflowAccess(tokens('flujos.access')).access).toBe(false);
  });
  it('rejects malformed JWT payloads for workflow admission', () => {
    for (const payload of ['bad', 'e30', 'W10']) {
      expect(
        workflowAccess({ ...tokens('flujos.resolver'), accessToken: `x.${payload}.x` }).access,
      ).toBe(false);
    }
  });
  it('keeps existing administrator grant', () => {
    expect(workflowAccess(tokens('usuarios.manage', ['AdministradorEmpresa'])).admin).toBe(true);
    expect(workflowAccess(tokens('usuarios.manage')).access).toBe(false);
  });
  it('prevents self approval and decisions on closed requests', () => {
    const access = workflowAccess(tokens(['flujos.solicitar', 'flujos.resolver']));
    expect(allowedDecisions(row, 'u', access)).toEqual(['cancelar']);
    expect(allowedDecisions(row, 'v', access)).toEqual(['aprobar', 'rechazar']);
    expect(allowedDecisions({ ...row, estado: 'aprobada' }, 'v', access)).toEqual([]);
  });
  it('rejects a stale tenant, context or page', () => {
    const page = { organizacionId: 'org', contextoId: 'ctx', pagina: 1, hayMas: false, items: [] };
    expect(matchesWorkflowPage(page, 'ORG', 'CTX', 1)).toBe(true);
    expect(matchesWorkflowPage(page, 'other', 'ctx', 1)).toBe(false);
    expect(matchesWorkflowPage(page, 'org', 'other', 1)).toBe(false);
    expect(matchesWorkflowPage(page, 'org', 'ctx', 2)).toBe(false);
  });
});

it('reissue is available only to the owner of a rejected or cancelled request', () => {
  const row = { solicitanteId: 'owner', estado: 'cancelada' } as ApprovalRequest;
  expect(canReissue(row, 'owner')).toBe(true);
  expect(canReissue({ ...row, estado: 'rechazada' }, 'owner')).toBe(true);
  expect(canReissue({ ...row, estado: 'aprobada' }, 'owner')).toBe(false);
  expect(canReissue({ ...row, estado: 'pendiente' }, 'owner')).toBe(false);
  expect(canReissue(row, 'other')).toBe(false);
});
