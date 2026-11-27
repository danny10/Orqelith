import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../auth/session.store';
import { workflowAccess } from '../api/workflow.contracts';
export const workflowGuard: CanActivateFn = () =>
  workflowAccess(inject(SessionStore).tokens()).access || inject(Router).parseUrl('/403');
