import { localErrorContext } from '../interceptors/local-error-context';
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { MyPersonalSpace } from './personal-space.contracts';

@Injectable({ providedIn: 'root' })
export class PersonalSpaceApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.authApi}/api/personal/espacio`;
  get() {
    return this.http.get<MyPersonalSpace>(this.url, { context: localErrorContext() });
  }
  create(nombre: string) {
    return this.http.post<MyPersonalSpace>(this.url, { nombre }, { context: localErrorContext() });
  }
  update(nombre: string, version: string) {
    return this.http.patch<MyPersonalSpace>(
      this.url,
      { nombre, version },
      { context: localErrorContext() },
    );
  }
}
