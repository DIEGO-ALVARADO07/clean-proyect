import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { Permisos } from '../../core/api/modelos';
import { MatCard, MatCardContent, MatCardHeader, MatCardTitle } from '@angular/material/card';
import { MatIcon } from '@angular/material/icon';
import { Sesion } from '../../core/auth/sesion';
import { TPipe } from '../../core/i18n/traductor';

/** Inicio provisional; el panel del Dueño (RF-REP-01) llega más adelante en la Fase 1. */
@Component({
  selector: 'app-inicio',
  imports: [MatButton, RouterLink, MatCard, MatCardHeader, MatCardTitle, MatCardContent, MatIcon, TPipe],
  template: `
    <h1>{{ 'inicio.hola' | t: { nombre: sesion.datos()?.nombre ?? '' } }}</h1>
    <p>{{ (sesion.esSuperAdmin() ? 'inicio.superAdmin' : 'inicio.empresa') | t }}</p>
    @if (!sesion.esSuperAdmin() && sesion.tienePermiso(permisos.clientesVer)) {
      <p><a matButton="filled" routerLink="/clientes"><mat-icon svgIcon="group" />{{ 'inicio.irClientes' | t }}</a></p>
    }

    @if (!sesion.esSuperAdmin()) {
      <mat-card appearance="outlined">
        <mat-card-header>
          <mat-card-title>{{ 'inicio.proximos' | t }}</mat-card-title>
        </mat-card-header>
        <mat-card-content>
          <ul class="proximos">
            <li><mat-icon svgIcon="public" />{{ 'inicio.proximo2' | t }}</li>
            <li><mat-icon svgIcon="edit_document" />{{ 'inicio.proximo3' | t }}</li>
            <li><mat-icon svgIcon="calendar_month" />{{ 'inicio.proximo4' | t }}</li>
          </ul>
        </mat-card-content>
      </mat-card>
    }
  `,
  styles: `
    .proximos {
      list-style: none;
      padding: 0;
      margin: 0.5rem 0 0;
      display: grid;
      gap: 0.75rem;
    }
    .proximos li {
      display: flex;
      align-items: center;
      gap: 0.6rem;
    }
    .proximos mat-icon {
      color: var(--mat-sys-primary);
    }
  `,
})
export class Inicio {
  protected readonly sesion = inject(Sesion);
  protected readonly permisos = Permisos;
}
