import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Observable, catchError, finalize, firstValueFrom, map, of, shareReplay, switchMap, tap, throwError } from 'rxjs';
import { Tokens } from '../api/modelos';
import { Traductor } from '../i18n/traductor';

/** Datos de la sesión leídos del token de acceso (el servidor es quien los valida). */
export interface DatosSesion {
  usuarioId: string;
  nombre: string;
  email: string;
  tenantId: string | null;
  idioma: string;
  roles: string[];
  permisos: string[];
  expira: number;
}

const CLAVE_REFRESH = 'sesion.refresh';
const ROL_SUPER_ADMIN = 'SuperAdmin';

/**
 * Sesión del usuario. El token de acceso (15 min) vive solo en memoria; el de renovación se guarda
 * para que la PWA siga abierta entre visitas, y el servidor lo rota en cada uso.
 */
@Injectable({ providedIn: 'root' })
export class Sesion {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly traductor = inject(Traductor);
  private readonly accessToken = signal<string | null>(null);
  private renovando: Observable<boolean> | null = null;

  readonly datos = computed(() => leerToken(this.accessToken()));
  readonly autenticado = computed(() => this.datos() !== null);
  readonly esSuperAdmin = computed(() => this.datos()?.roles.includes(ROL_SUPER_ADMIN) ?? false);

  get token(): string | null {
    return this.accessToken();
  }

  tienePermiso(permiso: string): boolean {
    return this.esSuperAdmin() || (this.datos()?.permisos.includes(permiso) ?? false);
  }

  login(email: string, password: string): Observable<void> {
    return this.http.post<Tokens>('/api/v1/auth/login', { email, password }).pipe(
      tap((t) => this.guardar(t)),
      map(() => undefined),
    );
  }

  /** Al abrir la app: si hay token de renovación, recupera la sesión sin pedir la contraseña. */
  restaurar(): Promise<boolean> {
    if (!localStorage.getItem(CLAVE_REFRESH)) return Promise.resolve(false);
    return firstValueFrom(this.renovar());
  }

  /** Renueva la sesión una sola vez aunque varias peticiones fallen a la vez con 401. */
  renovar(): Observable<boolean> {
    const refreshToken = localStorage.getItem(CLAVE_REFRESH);
    if (!refreshToken) return of(false);
    this.renovando ??= this.http.post<Tokens>('/api/v1/auth/refresh', { refreshToken }).pipe(
      tap((t) => this.guardar(t)),
      map(() => true),
      catchError(() => {
        this.limpiar();
        return of(false);
      }),
      finalize(() => (this.renovando = null)),
      shareReplay(1),
    );
    return this.renovando;
  }

  /** RF-PLT-06: guarda el idioma en el servidor y renueva la sesión para que el token lo lleve. */
  cambiarIdioma(idioma: 'en' | 'es'): Observable<boolean> {
    this.traductor.usar(idioma);
    return this.http.put('/api/v1/auth/yo/idioma', { idioma }).pipe(switchMap(() => this.renovar()));
  }

  salir(): void {
    this.cerrar();
    void this.router.navigateByUrl('/login');
  }

  /** Cierra la sesión de este dispositivo (y la revoca en el servidor) sin cambiar de pantalla. */
  cerrar(): void {
    const refreshToken = localStorage.getItem(CLAVE_REFRESH);
    this.limpiar();
    if (refreshToken) this.http.post('/api/v1/auth/logout', { refreshToken }).subscribe({ error: () => undefined });
  }

  private guardar(tokens: Tokens): void {
    this.accessToken.set(tokens.accessToken);
    localStorage.setItem(CLAVE_REFRESH, tokens.refreshToken);
    this.traductor.usar(this.datos()?.idioma);
  }

  private limpiar(): void {
    this.accessToken.set(null);
    localStorage.removeItem(CLAVE_REFRESH);
  }
}

/** Pone el token en las llamadas a /api y, ante un 401, renueva la sesión y reintenta una vez. */
export const interceptorSesion: HttpInterceptorFn = (req, next) => {
  const sesion = inject(Sesion);
  const router = inject(Router);
  if (!req.url.startsWith('/api/')) return next(req);

  const conToken = () => (sesion.token ? req.clone({ setHeaders: { Authorization: `Bearer ${sesion.token}` } }) : req);
  return next(conToken()).pipe(
    catchError((error: unknown) => {
      const esAuth = req.url.startsWith('/api/v1/auth/login') || req.url.startsWith('/api/v1/auth/refresh');
      if (!(error instanceof HttpErrorResponse) || error.status !== 401 || esAuth) return throwError(() => error);
      return sesion.renovar().pipe(
        switchMap((ok) => {
          if (ok) return next(conToken());
          void router.navigateByUrl('/login');
          return throwError(() => error);
        }),
      );
    }),
  );
};

export const soloConSesion: CanActivateFn = () => inject(Sesion).autenticado() || inject(Router).parseUrl('/login');

export const soloSinSesion: CanActivateFn = () => !inject(Sesion).autenticado() || inject(Router).parseUrl('/');

export const conPermiso =
  (permiso: string): CanActivateFn =>
  () =>
    inject(Sesion).tienePermiso(permiso) || inject(Router).parseUrl('/');

export const soloSuperAdmin: CanActivateFn = () => inject(Sesion).esSuperAdmin() || inject(Router).parseUrl('/');

function leerToken(token: string | null): DatosSesion | null {
  if (!token) return null;
  try {
    const base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const json = new TextDecoder().decode(Uint8Array.from(atob(base64), (c) => c.charCodeAt(0)));
    const c = JSON.parse(json) as Record<string, unknown>;
    const lista = (v: unknown) => (Array.isArray(v) ? (v as string[]) : v ? [String(v)] : []);
    return {
      usuarioId: String(c['sub']),
      nombre: String(c['name'] ?? ''),
      email: String(c['email'] ?? ''),
      tenantId: c['tenant_id'] ? String(c['tenant_id']) : null,
      idioma: String(c['idioma'] ?? 'en'),
      roles: lista(c['role']),
      permisos: lista(c['permiso']),
      expira: Number(c['exp'] ?? 0) * 1000,
    };
  } catch {
    return null;
  }
}
