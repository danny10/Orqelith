import { Injectable, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, switchMap, catchError, EMPTY, filter, finalize } from 'rxjs';
import type { Paged } from '../../core/api/contracts';
import type {
  ManagedFilter,
  ManagedMember,
} from '../../core/api/organization-management.contracts';
import { OrganizationManagementApi } from '../../core/api/organization-management.api';
import { problemMessage } from '../../core/api/problem-message';
import { WriteConflict } from '../../shared/ui/write-conflict';
import { readPageSize, writePageSize } from '../../shared/ui/page-preferences';
import { memberKey } from './member-selection';

/** Per-view list state; no global cache and no membership writes. */
@Injectable()
export class MemberListStore {
  private readonly api = inject(OrganizationManagementApi);
  private readonly destroy = inject(DestroyRef);
  private readonly owner = inject(WriteConflict);
  private readonly requests = new Subject<boolean>();
  readonly data = signal<Paged<ManagedMember> | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly selection = signal<ManagedMember[]>([]);
  readonly selectionKeys = computed(() => new Set(this.selection().map((m) => this.key(m))));
  pageSize = readPageSize('members');
  pageNumber = 1;
  criteria: ManagedFilter = {};

  constructor() {
    this.requests
      .pipe(
        switchMap((silent) => {
          const key = this.owner.contextKey();
          if (key === null) return EMPTY;
          this.loading.set(true);
          if (!silent) this.error.set('');
          return this.api.managedMembers(this.pageNumber, this.criteria, this.pageSize).pipe(
            filter(() => this.owner.isCurrent(key)),
            catchError((err: unknown) => {
              if (!silent && this.owner.isCurrent(key)) this.error.set(problemMessage(err));
              return EMPTY;
            }),
            finalize(() => this.loading.set(false)),
          );
        }),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe((result) => {
        this.data.set(result);
        if (result.pagina > Math.max(1, result.totalPaginas))
          this.page(Math.max(1, result.totalPaginas));
      });
  }

  key(member: ManagedMember): string {
    return member.membresias?.length ? member.usuarioId : memberKey(member);
  }
  refresh(silent = true): void {
    this.requests.next(silent);
  }
  page(page: number): void {
    this.pageNumber = page;
    this.selection.set([]);
    this.refresh(false);
  }
  search(criteria: ManagedFilter): void {
    this.criteria = criteria;
    this.page(1);
  }
  resize(size: number): void {
    this.pageSize = size;
    writePageSize('members', size);
    this.page(1);
  }
}
