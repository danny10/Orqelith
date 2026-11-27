import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { map, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../../core/api/contracts';
import { PersonalData } from '../../core/api/personal-data';

export interface UserProfile {
  id: string;
  nombreCompleto: string;
  email: string;
  activo: boolean;
  roles: string[];
  emailConfirmado?: boolean;
  mfaHabilitado?: boolean;
  datosPersonales?: PersonalData | null;
}

@Injectable({ providedIn: 'root' })
export class ProfileService {
  private readonly http = inject(HttpClient);

  getMe(): Observable<UserProfile> {
    return this.http.get<ApiResponse<UserProfile>>(`${environment.authApi}/api/usuarios/me`).pipe(
      map((response) => {
        if (!response.success || response.data === null) {
          throw new Error(response.message || 'No fue posible consultar el perfil.');
        }
        return response.data;
      }),
    );
  }
}
