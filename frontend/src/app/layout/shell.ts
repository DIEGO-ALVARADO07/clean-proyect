import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatTooltip } from '@angular/material/tooltip';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { Permisos } from '../core/api/modelos';
import { Sesion } from '../core/auth/sesion';
import { Idioma, TPipe, Traductor } from '../core/i18n/traductor';
import { Avisos } from '../core/ui/avisos';
import { SelectorIdioma } from './selector-idioma';

/** Marco de la app con sesión: barra superior con menú según permisos, idioma y salir. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatIconButton, MatIcon, MatTooltip, SelectorIdioma, TPipe],
  template: `
    <header class="barra">
      <a routerLink="/inicio" class="marca">{{ 'app.nombre' | t }}</a>
      <nav class="menu">
        <a routerLink="/inicio" routerLinkActive="activo">{{ 'menu.inicio' | t }}</a>
        @if (sesion.tienePermiso(permisos.clientesVer) && !sesion.esSuperAdmin()) {
          <a routerLink="/clientes" [class.activo]="enClientes()">{{ 'menu.clientes' | t }}</a>
        }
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
        <button matIconButton [attr.aria-label]="'menu.salir' | t" [matTooltip]="'menu.salir' | t" (click)="sesion.salir()">
          <mat-icon svgIcon="logout" />
        </button>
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
      background: var(--mat-sys-surface);
      border-bottom: 1px solid var(--mat-sys-outline-variant);
      position: sticky;
      top: 0;
      z-index: 10;
      flex-wrap: wrap;
    }
    .marca {
      font-weight: 700;
      color: var(--mat-sys-primary);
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
      border-radius: 999px;
      color: inherit;
      text-decoration: none;
    }
    .menu a.activo {
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
      font-weight: 600;
    }
    .acciones {
      margin-left: auto;
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }
    .usuario {
      color: var(--mat-sys-on-surface-variant);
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
  private readonly avisos = inject(Avisos);
  protected readonly permisos = Permisos;

  /** Las propiedades se abren desde un cliente: el menú Clientes queda marcado en ambas. */
  private readonly router = inject(Router);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map(() => this.router.url),
    ),
    { initialValue: this.router.url },
  );
  protected readonly enClientes = computed(() => /^\/(clientes|propiedades)(\/|\?|$)/.test(this.url()));

  protected cambiarIdioma(idioma: Idioma): void {
    this.sesion.cambiarIdioma(idioma).subscribe({ error: (e: unknown) => this.avisos.error(this.traductor.error(e)) });
  }
}
