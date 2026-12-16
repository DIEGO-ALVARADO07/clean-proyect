import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatFormField, MatLabel, MatPrefix, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatSlideToggle } from '@angular/material/slide-toggle';
import { MatTableModule } from '@angular/material/table';
import { Router, RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { ClienteResumen, ClientesApi, TelefonoPipe } from '../../core/api/clientes';
import { Permisos } from '../../core/api/modelos';
import { Sesion } from '../../core/auth/sesion';
import { TPipe, Traductor } from '../../core/i18n/traductor';
import { Avisos } from '../../core/ui/avisos';

const TAMANO = 25;

/** RF-CRM-06: lista de clientes con búsqueda rápida por nombre, teléfono, correo o dirección. */
@Component({
  selector: 'app-clientes',
  imports: [
    ReactiveFormsModule, RouterLink, MatButton, MatIconButton, MatIcon, MatFormField, MatLabel, MatPrefix, MatSuffix,
    MatInput, MatSlideToggle, MatTableModule, MatProgressBar, TPipe, TelefonoPipe,
  ],
  template: `
    <div class="titulo-pagina">
      <h1>{{ 'clientes.titulo' | t }}</h1>
      @if (puedeGestionar) {
        <a matButton="filled" routerLink="/clientes/nuevo"><mat-icon svgIcon="person_add" />{{ 'clientes.nuevo' | t }}</a>
      }
    </div>

    <div class="filtros">
      <mat-form-field class="buscar">
        <mat-label>{{ 'clientes.buscar' | t }}</mat-label>
        <mat-icon matPrefix svgIcon="search" />
        <input matInput type="search" [formControl]="buscar" autocomplete="off" />
        @if (buscar.value) {
          <button matIconButton matSuffix type="button" [attr.aria-label]="'clientes.quitar' | t" (click)="buscar.setValue('')">
            <mat-icon svgIcon="close" />
          </button>
        }
      </mat-form-field>
      <mat-slide-toggle [checked]="archivados()" (change)="verArchivados($event.checked)">
        {{ 'clientes.archivados' | t }}
      </mat-slide-toggle>
    </div>

    <div class="tabla">
      @if (cargando()) {
        <mat-progress-bar mode="indeterminate" />
      }
      <table mat-table [dataSource]="clientes()">
        <ng-container matColumnDef="nombre">
          <th mat-header-cell *matHeaderCellDef>{{ 'clientes.nombre' | t }}</th>
          <td mat-cell *matCellDef="let c">
            <a class="nombre" [routerLink]="['/clientes', c.id]">{{ c.nombre }}</a>
            @if (c.empresa) {
              <div class="sub">{{ c.empresa }}</div>
            }
          </td>
        </ng-container>
        <ng-container matColumnDef="contacto">
          <th mat-header-cell *matHeaderCellDef>{{ 'clientes.contacto' | t }}</th>
          <td mat-cell *matCellDef="let c">
            @if (c.telefono) {
              <div>{{ c.telefono | telefono }}</div>
            }
            @if (c.correo) {
              <div class="sub">{{ c.correo }}</div>
            }
          </td>
        </ng-container>
        <ng-container matColumnDef="etiquetas">
          <th mat-header-cell *matHeaderCellDef>{{ 'clientes.etiquetas' | t }}</th>
          <td mat-cell *matCellDef="let c">
            @for (e of c.etiquetas; track e) {
              <span class="etiqueta">{{ e }}</span>
            }
          </td>
        </ng-container>
        <ng-container matColumnDef="propiedades">
          <th mat-header-cell *matHeaderCellDef class="derecha">{{ 'clientes.propiedades' | t }}</th>
          <td mat-cell *matCellDef="let c" class="derecha">{{ c.propiedades }}</td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columnas"></tr>
        <tr mat-row *matRowDef="let fila; columns: columnas" class="fila" (click)="abrir(fila)"></tr>
        <tr class="mat-row" *matNoDataRow>
          <td class="mat-cell sin-datos" [attr.colspan]="columnas.length">
            @if (!cargando()) {
              {{ (buscar.value ? 'clientes.sinResultados' : 'clientes.vacio') | t }}
            }
          </td>
        </tr>
      </table>
    </div>

    @if (total() > tamano) {
      <div class="paginas">
        <span class="sub">{{ 'comun.de' | t: rango() }}</span>
        <button matButton type="button" [disabled]="pagina() === 1" (click)="irA(pagina() - 1)">{{ 'comun.anterior' | t }}</button>
        <button matButton type="button" [disabled]="pagina() * tamano >= total()" (click)="irA(pagina() + 1)">
          {{ 'comun.siguiente' | t }}
        </button>
      </div>
    }
  `,
  styles: `
    .filtros {
      display: flex;
      align-items: center;
      gap: 1rem;
      flex-wrap: wrap;
      margin-bottom: 1rem;
    }
    .buscar {
      flex: 1;
      min-width: 16rem;
    }
    .nombre {
      color: inherit;
      font-weight: 600;
      text-decoration: none;
    }
    .sub {
      font-size: 0.85rem;
    }
    .fila {
      cursor: pointer;
    }
    .fila:hover {
      background: var(--mat-sys-surface-container);
    }
    @media (max-width: 640px) {
      .tabla table {
        min-width: 0;
      }
      .mat-column-etiquetas,
      .mat-column-propiedades {
        display: none;
      }
    }
    .paginas {
      display: flex;
      justify-content: flex-end;
      align-items: center;
      gap: 0.5rem;
      margin-top: 0.75rem;
    }
  `,
})
export class Clientes {
  private readonly api = inject(ClientesApi);
  private readonly avisos = inject(Avisos);
  private readonly traductor = inject(Traductor);
  private readonly router = inject(Router);

  protected readonly puedeGestionar = inject(Sesion).tienePermiso(Permisos.clientesGestionar);
  protected readonly columnas = ['nombre', 'contacto', 'etiquetas', 'propiedades'];
  protected readonly tamano = TAMANO;
  protected readonly buscar = new FormControl('', { nonNullable: true });
  protected readonly clientes = signal<ClienteResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly archivados = signal(false);
  protected readonly pagina = signal(1);
  protected readonly total = signal(0);
  private peticion = 0;

  constructor() {
    this.buscar.valueChanges
      .pipe(debounceTime(250), distinctUntilChanged(), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe(() => this.irA(1));
    this.cargar();
  }

  protected rango(): Record<string, number> {
    const desde = (this.pagina() - 1) * TAMANO + 1;
    return { desde, hasta: Math.min(this.pagina() * TAMANO, this.total()), total: this.total() };
  }

  protected verArchivados(ver: boolean): void {
    this.archivados.set(ver);
    this.irA(1);
  }

  protected irA(pagina: number): void {
    this.pagina.set(pagina);
    this.cargar();
  }

  protected abrir(cliente: ClienteResumen): void {
    void this.router.navigate(['/clientes', cliente.id]);
  }

  private cargar(): void {
    const numero = ++this.peticion; // solo cuenta la respuesta de la última búsqueda
    this.cargando.set(true);
    this.api
      .listar({ buscar: this.buscar.value.trim(), activo: !this.archivados(), pagina: this.pagina(), tamano: TAMANO })
      .subscribe({
        next: (p) => {
          if (numero !== this.peticion) return;
          this.clientes.set(p.items);
          this.total.set(p.total);
          this.cargando.set(false);
        },
        error: (e: unknown) => {
          if (numero !== this.peticion) return;
          this.cargando.set(false);
          this.avisos.error(this.traductor.error(e));
        },
      });
  }
}
