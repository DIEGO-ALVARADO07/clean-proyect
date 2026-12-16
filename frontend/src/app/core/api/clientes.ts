import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, Pipe, PipeTransform, inject } from '@angular/core';
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { Observable } from 'rxjs';

/** Contratos del módulo Clientes y propiedades (RF-CRM). Mismos valores que los enums del backend. */

export type TipoCliente = 'persona' | 'empresa';
export type FuenteCliente =
  | 'otro'
  | 'sitio_web'
  | 'referido'
  | 'google'
  | 'redes_sociales'
  | 'puerta_a_puerta'
  | 'recurrente';
export type CanalContacto = 'correo' | 'telefono';
export type TipoPropiedad = 'residencial' | 'comercial';
export type RolEnPropiedad = 'dueno' | 'administrador' | 'inquilino';
export type TipoSuperficie =
  | 'entrada'
  | 'acera'
  | 'patio'
  | 'terraza'
  | 'piscina'
  | 'fachada'
  | 'techo'
  | 'ventanas'
  | 'canaletas'
  | 'cerca'
  | 'otra';
export type MaterialSuperficie =
  | 'concreto'
  | 'asfalto'
  | 'adoquin'
  | 'piedra'
  | 'ladrillo'
  | 'vinilo'
  | 'estuco'
  | 'madera'
  | 'compuesto'
  | 'teja_asfaltica'
  | 'metal'
  | 'vidrio'
  | 'otro';
export type UnidadMedida = 'pie2' | 'pie_lineal' | 'unidad';
export type TipoNota = 'general' | 'acceso' | 'mascota' | 'agua';

export const FUENTES: FuenteCliente[] = [
  'referido', 'google', 'sitio_web', 'redes_sociales', 'puerta_a_puerta', 'recurrente', 'otro',
];
export const ROLES_PROPIEDAD: RolEnPropiedad[] = ['dueno', 'administrador', 'inquilino'];
export const TIPOS_SUPERFICIE: TipoSuperficie[] = [
  'entrada', 'acera', 'patio', 'terraza', 'piscina', 'fachada', 'techo', 'ventanas', 'canaletas', 'cerca', 'otra',
];
export const MATERIALES: MaterialSuperficie[] = [
  'concreto', 'asfalto', 'adoquin', 'piedra', 'ladrillo', 'vinilo', 'estuco', 'madera', 'compuesto',
  'teja_asfaltica', 'metal', 'vidrio', 'otro',
];
export const UNIDADES: UnidadMedida[] = ['pie2', 'pie_lineal', 'unidad'];
export const TIPOS_NOTA: TipoNota[] = ['acceso', 'mascota', 'agua', 'general'];

export const ESTADOS_EEUU = [
  'AL', 'AK', 'AZ', 'AR', 'CA', 'CO', 'CT', 'DE', 'DC', 'FL', 'GA', 'HI', 'ID', 'IL', 'IN', 'IA', 'KS', 'KY',
  'LA', 'ME', 'MD', 'MA', 'MI', 'MN', 'MS', 'MO', 'MT', 'NE', 'NV', 'NH', 'NJ', 'NM', 'NY', 'NC', 'ND', 'OH',
  'OK', 'OR', 'PA', 'RI', 'SC', 'SD', 'TN', 'TX', 'UT', 'VT', 'VA', 'WA', 'WV', 'WI', 'WY', 'PR', 'VI', 'GU',
  'AS', 'MP',
];

/** Zonas horarias de EE. UU.; vacío = la de la empresa. */
export const ZONAS_EEUU = [
  'America/New_York', 'America/Chicago', 'America/Denver', 'America/Phoenix', 'America/Los_Angeles',
  'America/Anchorage', 'Pacific/Honolulu', 'America/Puerto_Rico',
];

export interface Pagina<T> {
  items: T[];
  numero: number;
  tamano: number;
  total: number;
  totalPaginas: number;
}

export interface Contacto {
  id?: string;
  canal: CanalContacto;
  valor: string;
  principal: boolean;
  admiteSms: boolean;
  etiqueta: string | null;
}

export interface ClienteResumen {
  id: string;
  tipo: TipoCliente;
  nombre: string;
  empresa: string | null;
  correo: string | null;
  telefono: string | null;
  etiquetas: string[];
  propiedades: number;
  activo: boolean;
  creadoEn: string;
}

export interface PropiedadDeCliente {
  id: string;
  direccion: string;
  direccion2: string | null;
  ciudad: string;
  estado: string;
  codigoPostal: string;
  tipo: TipoPropiedad;
  rol: RolEnPropiedad;
  facturarA: boolean;
  activa: boolean;
}

export interface Cliente {
  id: string;
  tipo: TipoCliente;
  nombre: string;
  empresa: string | null;
  fuente: FuenteCliente;
  direccionFacturacion: string | null;
  notas: string | null;
  etiquetas: string[];
  activo: boolean;
  creadoEn: string;
  contactos: Contacto[];
  propiedades: PropiedadDeCliente[];
}

export interface DatosCliente {
  tipo: TipoCliente;
  nombre: string;
  empresa: string | null;
  fuente: FuenteCliente;
  direccionFacturacion: string | null;
  notas: string | null;
  etiquetas: string[];
  contactos: Contacto[];
}

export interface Direccion {
  direccion: string;
  direccion2: string | null;
  ciudad: string;
  estado: string;
  codigoPostal: string;
  tipo: TipoPropiedad;
  pisos: number | null;
  latitud?: number | null;
  longitud?: number | null;
  zonaHoraria: string | null;
}

export interface ClienteVinculado {
  clienteId: string;
  nombre: string;
  rol: RolEnPropiedad;
  facturarA: boolean;
}

export interface Superficie {
  id: string | null;
  tipo: TipoSuperficie;
  material: MaterialSuperficie | null;
  medida: number | null;
  unidad: UnidadMedida;
  descripcion: string | null;
}

export interface Nota {
  id: string | null;
  tipo: TipoNota;
  /** null si es sensible y el usuario no puede verla (RF-CRM-08). */
  texto: string | null;
  sensible: boolean;
}

export interface Propiedad extends Direccion {
  id: string;
  activa: boolean;
  creadoEn: string;
  clientes: ClienteVinculado[];
  superficies: Superficie[];
  notas: Nota[];
}

export interface PropiedadResumen {
  id: string;
  direccion: string;
  direccion2: string | null;
  ciudad: string;
  estado: string;
  codigoPostal: string;
  tipo: TipoPropiedad;
  activa: boolean;
  clienteFacturaId: string | null;
  clienteFacturaNombre: string | null;
}

@Injectable({ providedIn: 'root' })
export class ClientesApi {
  private readonly http = inject(HttpClient);

  listar(filtro: { buscar?: string; activo?: boolean; etiqueta?: string; pagina?: number; tamano?: number }): Observable<Pagina<ClienteResumen>> {
    let params = new HttpParams();
    for (const [clave, valor] of Object.entries(filtro)) {
      if (valor !== undefined && valor !== null && valor !== '') params = params.set(clave, String(valor));
    }
    return this.http.get<Pagina<ClienteResumen>>('/api/v1/clientes', { params });
  }

  etiquetas(): Observable<string[]> {
    return this.http.get<string[]>('/api/v1/clientes/etiquetas');
  }

  obtener(id: string): Observable<Cliente> {
    return this.http.get<Cliente>(`/api/v1/clientes/${id}`);
  }

  crear(cliente: DatosCliente, propiedad: Direccion | null): Observable<Cliente> {
    return this.http.post<Cliente>('/api/v1/clientes', { cliente, propiedad });
  }

  actualizar(id: string, cliente: DatosCliente): Observable<Cliente> {
    return this.http.put<Cliente>(`/api/v1/clientes/${id}`, cliente);
  }

  cambiarEstado(id: string, activo: boolean): Observable<Cliente> {
    return this.http.post<Cliente>(`/api/v1/clientes/${id}/${activo ? 'reactivar' : 'archivar'}`, null);
  }

  propiedad(id: string): Observable<Propiedad> {
    return this.http.get<Propiedad>(`/api/v1/propiedades/${id}`);
  }

  crearPropiedad(clienteId: string, rol: RolEnPropiedad, propiedad: Direccion): Observable<Propiedad> {
    return this.http.post<Propiedad>('/api/v1/propiedades', { clienteId, rol, propiedad });
  }

  actualizarPropiedad(id: string, propiedad: Direccion, superficies: Superficie[], notas: Nota[]): Observable<Propiedad> {
    return this.http.put<Propiedad>(`/api/v1/propiedades/${id}`, { propiedad, superficies, notas });
  }

  cambiarEstadoPropiedad(id: string, activa: boolean): Observable<Propiedad> {
    return this.http.post<Propiedad>(`/api/v1/propiedades/${id}/${activa ? 'reactivar' : 'archivar'}`, null);
  }

  vincular(propiedadId: string, clienteId: string, rol: RolEnPropiedad, facturarA: boolean): Observable<Propiedad> {
    return this.http.put<Propiedad>(`/api/v1/propiedades/${propiedadId}/clientes/${clienteId}`, { rol, facturarA });
  }

  desvincular(propiedadId: string, clienteId: string): Observable<Propiedad> {
    return this.http.delete<Propiedad>(`/api/v1/propiedades/${propiedadId}/clientes/${clienteId}`);
  }
}

/** Mismas reglas que ContactoCliente.Telefono del backend: 10 dígitos de EE. UU. o + y código de país. */
export function telefonoValido(valor: string): boolean {
  const digitos = valor.replace(/\D/g, '');
  if (valor.trim().startsWith('+')) return digitos.length >= 8 && digitos.length <= 15;
  return digitos.length === 10 || (digitos.length === 11 && digitos.startsWith('1'));
}

export const validarTelefono: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  !control.value || telefonoValido(String(control.value)) ? null : { telefono: true };

export const PATRON_CODIGO_POSTAL = /^\d{5}(-\d{4})?$/;

/** +13055551234 → (305) 555-1234; los internacionales se dejan como vienen. */
export function formatearTelefono(valor: string | null | undefined): string {
  if (!valor) return '';
  const m = /^\+1(\d{3})(\d{3})(\d{4})$/.exec(valor);
  return m ? `(${m[1]}) ${m[2]}-${m[3]}` : valor;
}

@Pipe({ name: 'telefono' })
export class TelefonoPipe implements PipeTransform {
  transform(valor: string | null | undefined): string {
    return formatearTelefono(valor);
  }
}

/** Una línea: "123 Ocean Dr, Apt 4, Miami, FL 33139". */
export function direccionEnLinea(p: Pick<Direccion, 'direccion' | 'direccion2' | 'ciudad' | 'estado' | 'codigoPostal'>): string {
  return [p.direccion, p.direccion2, p.ciudad, `${p.estado} ${p.codigoPostal}`].filter(Boolean).join(', ');
}

/** Enlace para abrir la dirección en Google Maps (búsqueda, sin API key). */
export function enlaceMapa(p: Pick<Direccion, 'direccion' | 'direccion2' | 'ciudad' | 'estado' | 'codigoPostal'>): string {
  return `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(direccionEnLinea(p))}`;
}
