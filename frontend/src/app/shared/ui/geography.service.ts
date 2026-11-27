import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
@Injectable({ providedIn: 'root' })
export class GeographyService {
  private readonly http = inject(HttpClient);
  private readonly data = signal<Record<string, Record<string, string[]>>>({});
  private readonly pending = new Set<string>();
  readonly errors = signal<Record<string, boolean>>({});
  load(country: string | null): void {
    if (!country || this.data()[country] || this.pending.has(country)) return;
    this.pending.add(country);
    this.errors.update((v) => ({ ...v, [country]: false }));
    this.http
      .get<Record<string, string[]>>(
        `${environment.authApi}/api/catalogos/geografia/${encodeURIComponent(country)}`,
      )
      .subscribe({
        next: (data) => {
          this.pending.delete(country);
          this.data.update((v) => ({ ...v, [country]: data }));
        },
        error: () => {
          this.pending.delete(country);
          this.errors.update((v) => ({ ...v, [country]: true }));
        },
      });
  }
  regions(country: string | null) {
    return Object.keys(this.data()[country ?? ''] ?? {})
      .filter(Boolean)
      .map((value) => ({ value, label: value }));
  }
  cities(country: string | null, region: string | null) {
    return (this.data()[country ?? '']?.[region ?? ''] ?? []).map((value) => ({
      value,
      label: value,
    }));
  }
}
