import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Tokens } from '../api/modelos';
import { Sesion, interceptorSesion } from './sesion';

/** Token JWT de prueba (sin firma válida: el navegador solo lee los datos, el servidor valida). */
function jwt(claims: Record<string, unknown>): string {
  const b64 = (o: unknown) => btoa(JSON.stringify(o)).replace(/=+$/, '').replace(/\+/g, '-').replace(/\//g, '_');
  return `${b64({ alg: 'HS256' })}.${b64(claims)}.firma`;
}

function tokens(claims: Record<string, unknown>, refresh = 'refresh-1'): Tokens {
  return { accessToken: jwt(claims), accessTokenExpiraEn: '', refreshToken: refresh, refreshTokenExpiraEn: '' };
}

describe('Sesion', () => {
  let sesion: Sesion;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'login', children: [] }]), provideHttpClient(withInterceptors([interceptorSesion])), provideHttpClientTesting()],
    });
    sesion = TestBed.inject(Sesion);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('al iniciar sesión lee los datos del token y guarda solo el token de renovación', () => {
    sesion.login('ana@acme.test', 'Clave1234').subscribe();
    http.expectOne('/api/v1/auth/login').flush(
      tokens({ sub: 'u1', name: 'Ana', email: 'ana@acme.test', tenant_id: 't1', idioma: 'es', role: 'DUENO', permiso: ['usuarios.gestionar', 'auditoria.ver'] }),
    );

    expect(sesion.datos()?.nombre).toBe('Ana');
    expect(sesion.datos()?.tenantId).toBe('t1');
    expect(sesion.tienePermiso('usuarios.gestionar')).toBe(true);
    expect(sesion.tienePermiso('finanzas.ver')).toBe(false);
    expect(sesion.esSuperAdmin()).toBe(false);
    expect(localStorage.getItem('sesion.refresh')).toBe('refresh-1');
    expect(localStorage.getItem('idioma')).toBe('es');
  });

  it('el Super Admin tiene todos los permisos', () => {
    sesion.login('sa@plataforma.test', 'Clave1234').subscribe();
    http.expectOne('/api/v1/auth/login').flush(tokens({ sub: 'sa', name: 'SA', role: ['SuperAdmin'] }));

    expect(sesion.esSuperAdmin()).toBe(true);
    expect(sesion.tienePermiso('cualquier.permiso')).toBe(true);
  });

  it('ante un 401 renueva la sesión una vez y reintenta con el token nuevo', () => {
    sesion.login('ana@acme.test', 'Clave1234').subscribe();
    http.expectOne('/api/v1/auth/login').flush(tokens({ sub: 'u1', name: 'Ana' }));
    let respuesta: unknown;

    TestBed.inject(HttpClient).get('/api/v1/usuarios').subscribe((r) => (respuesta = r));
    http.expectOne('/api/v1/usuarios').flush(null, { status: 401, statusText: 'Unauthorized' });
    const renovar = http.expectOne('/api/v1/auth/refresh');
    expect(renovar.request.body).toEqual({ refreshToken: 'refresh-1' });
    renovar.flush(tokens({ sub: 'u1', name: 'Ana renovada' }, 'refresh-2'));
    const reintento = http.expectOne('/api/v1/usuarios');
    expect(reintento.request.headers.get('Authorization')).toContain('Bearer ');
    reintento.flush([]);

    expect(respuesta).toEqual([]);
    expect(sesion.datos()?.nombre).toBe('Ana renovada');
    expect(localStorage.getItem('sesion.refresh')).toBe('refresh-2');
  });

  it('si la renovación falla, cierra la sesión', () => {
    sesion.login('ana@acme.test', 'Clave1234').subscribe();
    http.expectOne('/api/v1/auth/login').flush(tokens({ sub: 'u1', name: 'Ana' }));

    TestBed.inject(HttpClient).get('/api/v1/usuarios').subscribe({ error: () => undefined });
    http.expectOne('/api/v1/usuarios').flush(null, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/v1/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(sesion.autenticado()).toBe(false);
    expect(localStorage.getItem('sesion.refresh')).toBeNull();
  });
});
