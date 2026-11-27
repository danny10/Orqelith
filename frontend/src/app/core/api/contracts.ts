export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T | null;
}
export interface AuthTokens {
  userId: string;
  email: string;
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken?: string;
  roles: string[];
  organizationId?: string | null;
  organizationName?: string | null;
  contextId?: string | null;
  cambioContrasenaPendiente?: boolean;
  cuentaPersonal?: boolean;
}
export interface Organization {
  organizacionId: string;
  nombre: string;
  rol: string;
  permisos: string | string[];
}
export interface Paged<T> {
  pagina: number;
  tamanoPagina: number;
  totalRegistros: number;
  totalPaginas: number;
  registros: T[];
}
export interface Problem {
  title?: string;
  detail?: string;
  status?: number;
  traceId?: string;
}
export interface LoginRequest {
  email: string;
  password: string;
  codigoMfa: string | null;
}
export interface RegisterRequest {
  nombreCompleto: string;
  email: string;
  password: string;
}

export interface GlobalOrganization {
  id: string;
  nombre: string;
  activa: boolean;
}
export interface UserSession {
  sesionId: string;
  fechaCreacionUtc: string;
  expiraUtc: string;
}
