import {
  Directive,
  TemplateRef,
  ViewContainerRef,
  computed,
  effect,
  inject,
  input,
} from '@angular/core';
import { SessionStore } from '../../core/auth/session.store';

@Directive({ selector: '[appHasRole]', standalone: true })
export class HasRoleDirective {
  readonly appHasRole = input.required<string | readonly string[]>();
  private readonly session = inject(SessionStore);
  private readonly template = inject(TemplateRef<unknown>);
  private readonly container = inject(ViewContainerRef);
  private readonly visible = computed(() => {
    const requirement = this.appHasRole();
    const roles = typeof requirement === 'string' ? [requirement] : requirement;
    return roles.some((role) => this.session.roles().includes(role));
  });
  constructor() {
    effect(() => {
      this.container.clear();
      if (this.visible()) this.container.createEmbeddedView(this.template);
    });
  }
}
