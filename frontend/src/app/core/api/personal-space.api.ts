import { LOCAL_ERROR_PRESENTATION } from '../interceptors/error.interceptor';
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { MyPersonalSpace } from './personal-space.contracts';

@Injectable({ providedIn: 'root' })
export class PersonalSpaceApi {
  private localContext() {
    return new HttpContext().set(LOCAL_ERROR_PRESENTATION, true);
  }
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.authApi}/api/personal/espacio`;
  get() {
    return this.http.get<MyPersonalSpace>(this.url, { context: this.localContext() });
  }
  create(nombre: string) {
    return this.http.post<MyPersonalSpace>(this.url, { nombre }, { context: this.localContext() });
  }
  update(nombre: string, version: string) {
    return this.http.put<MyPersonalSpace>(
      this.url,
      { nombre, version },
      { context: this.localContext() },
    );
  }
}
