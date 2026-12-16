import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Permisos } from '../core/api/modelos';
import { Sesion } from '../core/auth/sesion';
import { Idioma, Traductor } from '../core/i18n/traductor';
import { TPipe } from '../core/i18n/traductor';
import { SelectorIdioma } from './selector-idioma';

/** Marco de la app con sesión: barra superior con menú según permisos, idioma y salir. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Button, SelectorIdioma, TPipe],
  template: `
    <header class="barra">
      <a routerLink="/inicio" class="marca">{{ 'app.nombre' | t }}</a>
      <nav class="menu">
        <a routerLink="/inicio" routerLinkActive="activo">{{ 'menu.inicio' | t }}</a>
        @if (sesion.tienePermiso(permisos.usuariosGestionar) && !sesion.esSuperAdmin()) {
          <a routerLink="/equipo" routerLinkActive="activo">{{ 'menu.usuarios' | t }}</a>
        }
        @if (sesion.esSuperAdmin()) {
          <a routerLink="/empresas" routerLinkActive="activo">{{ 'menu.empresas' | t }}</a>
        }
      </nav>
      <div class="acciones">
        <app-selector-idioma [delegar]="true" (cambio)="cambiarIdioma($event)" />
        <span class="usuario">{{ sesion.datos()?.nombre }}</span>
        <p-button icon="pi pi-sign-out" [text]="true" [ariaLabel]="'menu.salir' | t" (onClick)="sesion.salir()" />
      </div>
    </header>
    <main class="contenido">
      <router-outlet />
    </main>
  `,
  styles: `
    .barra {
      display: flex;
      align-items: center;
      gap: 1rem;
      padding: 0.5rem 1rem;
      background: var(--p-surface-0, #fff);
      border-bottom: 1px solid var(--p-surface-200, #e5e7eb);
      position: sticky;
      top: 0;
      z-index: 10;
      flex-wrap: wrap;
    }
    .marca {
      font-weight: 700;
      color: var(--p-primary-color);
      text-decoration: none;
      font-size: 1.1rem;
    }
    .menu {
      display: flex;
      gap: 0.25rem;
      flex: 1;
    }
    .menu a {
      padding: 0.5rem 0.75rem;
      border-radius: 0.5rem;
      color: inherit;
      text-decoration: none;
    }
    .menu a.activo {
      background: var(--p-primary-50, #ecfdf5);
      color: var(--p-primary-700, #047857);
      font-weight: 600;
    }
    .acciones {
      margin-left: auto;
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }
    .usuario {
      color: var(--p-text-muted-color, #6b7280);
      font-size: 0.9rem;
    }
    .contenido {
      max-width: 1100px;
      margin: 0 auto;
      padding: 1.25rem 1rem 3rem;
    }
    @media (max-width: 640px) {
      .usuario {
        display: none;
      }
      .menu {
        order: 3;
        flex-basis: 100%;
      }
    }
  `,
})
export class Shell {
  protected readonly sesion = inject(Sesion);
  private readonly traductor = inject(Traductor);
  private readonly mensajes = inject(MessageService);
  protected readonly permisos = Permisos;

  protected cambiarIdioma(idioma: Idioma): void {
    this.sesion.cambiarIdioma(idioma).subscribe({
      error: (e: unknown) => this.mensajes.add({ severity: 'error', summary: this.traductor.error(e) }),
    });
  }
}
