import { EMPTY, Observable, defer, expand, map, reduce } from 'rxjs';
import { matchesWorkflowPage, Reviewer, WorkflowPage } from './workflow.contracts';

/** Read all eligible reviewer pages only when a picker is opened. Never mix contexts. */
export function collectReviewers(
  load: (page: number) => Observable<WorkflowPage<Reviewer>>,
  org: string,
  ctx: string,
): Observable<readonly Reviewer[]> {
  const read = (page: number) =>
    load(page).pipe(
      map((result) => {
        if (
          !matchesWorkflowPage(result, org, ctx, page) ||
          (result.hayMas && (!result.items.length || page >= 10000))
        ) {
          throw new Error(
            'No fue posible completar el catálogo de responsables del contexto actual.',
          );
        }
        return result;
      }),
    );
  return defer(() =>
    read(1).pipe(
      expand((result) => (result.hayMas ? read(result.pagina + 1) : EMPTY), 1),
      reduce((items, page) => {
        for (const reviewer of page.items) items.set(reviewer.usuarioId.toLowerCase(), reviewer);
        return items;
      }, new Map<string, Reviewer>()),
      map((items) => Array.from(items.values())),
    ),
  );
}
