import { Component, inject } from '@angular/core';
import { Card } from 'primeng/card';
import { Sesion } from '../../core/auth/sesion';
import { TPipe } from '../../core/i18n/traductor';

/** Inicio provisional de la Fase 0; el panel del Dueño (RF-REP-01) llega en la Fase 1. */
@Component({
  selector: 'app-inicio',
  imports: [Card, TPipe],
  template: `
    <h1>{{ 'inicio.hola' | t: { nombre: sesion.datos()?.nombre ?? '' } }}</h1>
    <p>{{ (sesion.esSuperAdmin() ? 'inicio.superAdmin' : 'inicio.empresa') | t }}</p>

    @if (!sesion.esSuperAdmin()) {
      <p-card [header]="'inicio.proximos' | t">
        <ul class="proximos">
          <li><i class="pi pi-users"></i>{{ 'inicio.proximo1' | t }}</li>
          <li><i class="pi pi-globe"></i>{{ 'inicio.proximo2' | t }}</li>
          <li><i class="pi pi-file-edit"></i>{{ 'inicio.proximo3' | t }}</li>
          <li><i class="pi pi-calendar"></i>{{ 'inicio.proximo4' | t }}</li>
        </ul>
      </p-card>
    }
  `,
  styles: `
    .proximos {
      list-style: none;
      padding: 0;
      margin: 0;
      display: grid;
      gap: 0.75rem;
    }
    .proximos i {
      margin-right: 0.6rem;
      color: var(--p-primary-color);
    }
  `,
})
export class Inicio {
  protected readonly sesion = inject(Sesion);
}
