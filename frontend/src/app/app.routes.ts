import { Routes } from '@angular/router';
import { Permisos } from './core/api/modelos';
import { conPermiso, soloConSesion, soloSinSesion, soloSuperAdmin } from './core/auth/sesion';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [soloSinSesion],
    loadComponent: () => import('./features/auth/login').then((m) => m.Login),
  },
  {
    // Público: el enlace llega por correo al invitado (RF-PLT-04).
    path: 'aceptar-invitacion',
    loadComponent: () => import('./features/auth/aceptar-invitacion').then((m) => m.AceptarInvitacion),
  },
  {
    path: '',
    canActivate: [soloConSesion],
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'inicio' },
      { path: 'inicio', loadComponent: () => import('./features/inicio/inicio').then((m) => m.Inicio) },
      {
        path: 'clientes',
        canActivate: [conPermiso(Permisos.clientesVer)],
        loadComponent: () => import('./features/clientes/clientes').then((m) => m.Clientes),
      },
      {
        path: 'clientes/nuevo',
        canActivate: [conPermiso(Permisos.clientesGestionar)],
        loadComponent: () => import('./features/clientes/cliente-form').then((m) => m.ClienteForm),
      },
      {
        path: 'clientes/:id',
        canActivate: [conPermiso(Permisos.clientesVer)],
        loadComponent: () => import('./features/clientes/cliente-detalle').then((m) => m.ClienteDetalle),
      },
      {
        path: 'clientes/:id/editar',
        canActivate: [conPermiso(Permisos.clientesGestionar)],
        loadComponent: () => import('./features/clientes/cliente-form').then((m) => m.ClienteForm),
      },
      {
        // ?cliente=<id>: la propiedad nace vinculada a ese cliente.
        path: 'propiedades/nueva',
        canActivate: [conPermiso(Permisos.clientesGestionar)],
        loadComponent: () => import('./features/clientes/propiedad-form').then((m) => m.PropiedadForm),
      },
      {
        path: 'propiedades/:id',
        canActivate: [conPermiso(Permisos.clientesVer)],
        loadComponent: () => import('./features/clientes/propiedad-detalle').then((m) => m.PropiedadDetalle),
      },
      {
        path: 'propiedades/:id/editar',
        canActivate: [conPermiso(Permisos.clientesGestionar)],
        loadComponent: () => import('./features/clientes/propiedad-form').then((m) => m.PropiedadForm),
      },
      {
        path: 'equipo',
        canActivate: [conPermiso(Permisos.usuariosGestionar)],
        loadComponent: () => import('./features/usuarios/usuarios').then((m) => m.Usuarios),
      },
      {
        path: 'empresas',
        canActivate: [soloSuperAdmin],
        loadComponent: () => import('./features/super-admin/empresas').then((m) => m.Empresas),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
