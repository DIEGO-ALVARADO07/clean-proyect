/**
 * Contratos de la API (Fase 0). Escritos a mano por ahora; cuando crezca la API se generarán
 * desde /openapi/v1.json (ver docs/02-arquitectura-y-src.md).
 */

export interface Tokens {
  accessToken: string;
  accessTokenExpiraEn: string;
  refreshToken: string;
  refreshTokenExpiraEn: string;
}

export type EstadoUsuario = 'invitado' | 'activo' | 'bloqueado' | 'inactivo';
export type EstadoEmpresa = 'activo' | 'suspendido' | 'cancelado';
export type CodigoRol = 'DUENO' | 'OFICINA' | 'TECNICO';

export interface Usuario {
  id: string;
  tenantId: string | null;
  nombre: string;
  email: string;
  idioma: 'en' | 'es';
  estado: EstadoUsuario;
  roles: CodigoRol[];
  ultimoAcceso: string | null;
}

export interface InvitarUsuario {
  nombre: string;
  email: string;
  rol: 'OFICINA' | 'TECNICO';
  idioma: 'en' | 'es';
}

export interface Empresa {
  id: string;
  nombreComercial: string;
  estadoEeuu: string | null;
  zonaHoraria: string;
  plan: string;
  estado: EstadoEmpresa;
  usuarios: number;
  creadoEn: string;
}

export interface CrearEmpresa {
  nombreComercial: string;
  estadoEeuu: string;
  zonaHoraria: string;
  idioma: 'en' | 'es';
  planCodigo: string;
  duenoNombre: string;
  duenoEmail: string;
  duenoPassword: string;
}

/** Mismos códigos que backend/.../Seguridad/Permisos.cs. */
export const Permisos = {
  usuariosGestionar: 'usuarios.gestionar',
  empresaConfigurar: 'empresa.configurar',
  auditoriaVer: 'auditoria.ver',
  clientesVer: 'clientes.ver',
  clientesGestionar: 'clientes.gestionar',
} as const;
